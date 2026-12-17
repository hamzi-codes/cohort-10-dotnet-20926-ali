using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using TaskManagement.Api.Data;
using TaskManagement.Api.Dtos;
using TaskManagement.Api.Entities;
using TaskManagement.Api.Exceptions;
using TaskManagement.Api.Services;
using TaskManagement.Api.Tests.Infrastructure;

namespace TaskManagement.Api.Tests.Services;

public sealed class TaskServiceTests : IDisposable
{
    private static readonly Caller Creator = new(1, IsAdmin: false);
    private static readonly Caller Assignee = new(2, IsAdmin: false);
    private static readonly Caller Stranger = new(3, IsAdmin: false);
    private static readonly Caller Admin = new(4, IsAdmin: true);

    private readonly TestDatabase _database = new();
    private readonly AppDbContext _db;
    private readonly TaskService _service;
    private readonly FakeNotifier _notifier = new();

    public TaskServiceTests()
    {
        _db = _database.CreateContext();
        foreach (var (id, name) in new[] { (1, "Creator"), (2, "Assignee"), (3, "Stranger"), (4, "Admin") })
        {
            _db.Users.Add(new User { Id = id, FullName = name, Email = $"{name}@example.com", PasswordHash = "x" });
        }

        _db.SaveChanges();
        _service = new TaskService(_db, TimeProvider.System, _notifier, NullLogger<TaskService>.Instance);
    }

    private Task<TaskDetailDto> CreateAsync(string title = "Write report") =>
        _service.CreateAsync(Creator, new TaskRequest(title, AssigneeId: Assignee.Id, CategoryId: 1));

    private Task<PagedResult<TaskSummaryDto>> ListAsync(Caller caller, TaskQuery? query = null) =>
        _service.ListAsync(caller, query ?? new TaskQuery());

    [Fact]
    public async Task Create_SavesAllFields()
    {
        var due = new DateOnly(2027, 1, 11);

        var task = await _service.CreateAsync(Creator,
            new TaskRequest("  Ship it  ", " Details ", TaskPriority.High, TaskItemStatus.InProgress, due, 1, Assignee.Id));

        Assert.Equal("Ship it", task.Title);
        Assert.Equal("Details", task.Description);
        Assert.Equal(TaskPriority.High, task.Priority);
        Assert.Equal(due, task.DueDate);
        Assert.Equal("Work", task.CategoryName);
        Assert.Equal("Assignee", task.AssigneeName);
        Assert.Equal("Creator", task.CreatedByName);
        Assert.Equal(DateTimeKind.Utc, task.CreatedAt.Kind);
        Assert.True(task.CanEdit);
    }

    [Fact]
    public async Task Changes_AreAnnouncedToEveryoneInvolved()
    {
        var task = await CreateAsync();
        await _service.UpdateAsync(Creator, task.Id, new TaskRequest("Moved", AssigneeId: Stranger.Id));
        await _service.DeleteAsync(Creator, task.Id);

        Assert.Equal(
            [[Creator.Id, Assignee.Id], [Creator.Id, Stranger.Id, Assignee.Id], [Creator.Id, Stranger.Id]],
            _notifier.Calls.Select(ids => ids.ToArray()));
    }

    [Theory]
    [InlineData(99, null)]
    [InlineData(null, 99)]
    public async Task Create_WithUnknownReference_ThrowsBadRequest(int? categoryId, int? assigneeId)
    {
        var request = new TaskRequest("Task", CategoryId: categoryId, AssigneeId: assigneeId);

        await Assert.ThrowsAsync<BadRequestException>(() => _service.CreateAsync(Creator, request));
        Assert.Empty(_db.Tasks);
    }

    [Fact]
    public async Task List_ShowsTasksToCreatorAssigneeAndAdminOnly()
    {
        await CreateAsync();

        Assert.Single((await ListAsync(Creator)).Items);
        Assert.Single((await ListAsync(Assignee)).Items);
        Assert.Single((await ListAsync(Admin)).Items);
        Assert.Empty((await ListAsync(Stranger)).Items);
    }

    [Fact]
    public async Task List_PutsTasksWithoutDueDateLast()
    {
        await _service.CreateAsync(Creator, new TaskRequest("Someday"));
        await _service.CreateAsync(Creator, new TaskRequest("Later", DueDate: new DateOnly(2027, 2, 1)));
        await _service.CreateAsync(Creator, new TaskRequest("Soon", DueDate: new DateOnly(2027, 1, 1)));

        var titles = (await ListAsync(Creator)).Items.Select(t => t.Title);

        Assert.Equal(["Soon", "Later", "Someday"], titles);
    }

    [Theory]
    [InlineData("report", null, null, "Write report")]
    [InlineData("BUDGET", null, null, "Plan")]
    [InlineData("100%", null, null, "100% done")]
    [InlineData(null, TaskItemStatus.Completed, null, "100% done")]
    [InlineData(null, null, TaskPriority.High, "Plan")]
    public async Task List_AppliesSearchAndFilters(
        string? search, TaskItemStatus? status, TaskPriority? priority, string expected)
    {
        await _service.CreateAsync(Creator, new TaskRequest("Write report"));
        await _service.CreateAsync(Creator, new TaskRequest("Plan", "Budget numbers", TaskPriority.High));
        await _service.CreateAsync(Creator, new TaskRequest("100% done", Status: TaskItemStatus.Completed));

        var result = await ListAsync(Creator, new TaskQuery { Search = search, Status = status, Priority = priority });

        Assert.Equal(expected, Assert.Single(result.Items).Title);
    }

    [Fact]
    public async Task List_FiltersByCategoryAndAssignee()
    {
        await CreateAsync("Mine");
        await _service.CreateAsync(Creator, new TaskRequest("Other"));

        var result = await ListAsync(Creator, new TaskQuery { CategoryId = 1, AssigneeId = Assignee.Id });

        Assert.Equal("Mine", Assert.Single(result.Items).Title);
    }

    [Fact]
    public async Task List_ReturnsOnePageAndTheTotal()
    {
        foreach (var number in Enumerable.Range(1, 5))
        {
            await _service.CreateAsync(Creator, new TaskRequest($"Task {number}"));
        }

        var page = await ListAsync(Creator, new TaskQuery { Page = 2, PageSize = 2 });

        Assert.Equal(5, page.Total);
        Assert.Equal(["Task 3", "Task 4"], page.Items.Select(t => t.Title));
    }

    [Fact]
    public async Task Summary_CountsVisibleTasksByStatus()
    {
        await _service.CreateAsync(Creator, new TaskRequest("A"));
        await _service.CreateAsync(Creator, new TaskRequest("B", Status: TaskItemStatus.Completed));
        await _service.CreateAsync(Stranger, new TaskRequest("C", Status: TaskItemStatus.InProgress));

        Assert.Equal(new DashboardSummaryDto(2, 1, 0, 1), await _service.SummaryAsync(Creator));
        Assert.Equal(new DashboardSummaryDto(3, 1, 1, 1), await _service.SummaryAsync(Admin));
    }

    [Fact]
    public async Task Stranger_CannotTellThatATaskExists()
    {
        var task = await CreateAsync();

        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetAsync(Stranger, task.Id));
        await Assert.ThrowsAsync<NotFoundException>(() => _service.UpdateAsync(Stranger, task.Id, new TaskRequest("x")));
        await Assert.ThrowsAsync<NotFoundException>(() => _service.ChangeStatusAsync(Stranger, task.Id, TaskItemStatus.Completed));
        await Assert.ThrowsAsync<NotFoundException>(() => _service.DeleteAsync(Stranger, task.Id));
    }

    [Fact]
    public async Task Assignee_CanChangeStatusButNotEditOrDelete()
    {
        var task = await CreateAsync();

        var moved = await _service.ChangeStatusAsync(Assignee, task.Id, TaskItemStatus.Completed);

        Assert.Equal(TaskItemStatus.Completed, moved.Status);
        Assert.NotNull(moved.UpdatedAt);
        Assert.False(moved.CanEdit);
        await Assert.ThrowsAsync<ForbiddenException>(() => _service.UpdateAsync(Assignee, task.Id, new TaskRequest("x")));
        await Assert.ThrowsAsync<ForbiddenException>(() => _service.DeleteAsync(Assignee, task.Id));
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(4, true)]
    public async Task CreatorAndAdmin_CanEditAndDelete(int callerId, bool isAdmin)
    {
        var caller = new Caller(callerId, isAdmin);
        var task = await CreateAsync();

        var updated = await _service.UpdateAsync(caller, task.Id, new TaskRequest("Renamed"));
        await _service.DeleteAsync(caller, task.Id);

        Assert.Equal("Renamed", updated.Title);
        Assert.Null(updated.AssigneeId);
        Assert.Empty(await _db.Tasks.ToListAsync());
    }

    public void Dispose()
    {
        _db.Dispose();
        _database.Dispose();
    }
}
