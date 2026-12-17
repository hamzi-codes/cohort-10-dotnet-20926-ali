using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using TaskManagement.Api.Data;
using TaskManagement.Api.Dtos;
using TaskManagement.Api.Entities;
using TaskManagement.Api.Services;
using TaskManagement.Api.Tests.Infrastructure;

namespace TaskManagement.Api.Tests.Services;

public sealed class TaskTransferServiceTests : IDisposable
{
    private static readonly Caller Owner = new(1, IsAdmin: false);

    private readonly TestDatabase _database = new();
    private readonly AppDbContext _db;
    private readonly FakeNotifier _notifier = new();
    private readonly TaskTransferService _service;

    public TaskTransferServiceTests()
    {
        _db = _database.CreateContext();
        foreach (var (id, name) in new[] { (1, "Owner"), (2, "Helper"), (3, "Twin"), (4, "Twin") })
        {
            _db.Users.Add(new User { Id = id, FullName = name, Email = $"user{id}@example.com", PasswordHash = "x" });
        }

        _db.SaveChanges();
        _service = new TaskTransferService(_db, TimeProvider.System, _notifier, NullLogger<TaskTransferService>.Instance);
    }

    private Task<ImportResult> ImportAsync(string text) =>
        _service.ImportAsync(Owner, new MemoryStream(Encoding.UTF8.GetBytes(text)));

    [Fact]
    public async Task Export_HasOnlyVisibleTasksThatMatch()
    {
        _db.Tasks.Add(new TaskItem { Title = "Mine high", CreatedById = 1, Priority = TaskPriority.High });
        _db.Tasks.Add(new TaskItem { Title = "Mine low", CreatedById = 1, Priority = TaskPriority.Low });
        _db.Tasks.Add(new TaskItem { Title = "Not mine", CreatedById = 2, Priority = TaskPriority.High });
        await _db.SaveChangesAsync();

        var bytes = await _service.ExportAsync(Owner, new TaskQuery { Priority = TaskPriority.High });

        var row = Assert.Single(await TaskCsv.ReadAsync(new MemoryStream(bytes)));
        Assert.Equal("Mine high", row.Title);
    }

    [Fact]
    public async Task Import_CreatesTasksOwnedByTheCaller()
    {
        var result = await ImportAsync(
            "Title,Description,Priority,Status,DueDate,Category,Assignee\n" +
            "Plan,Notes,high,In progress,2027-01-11,work,helper\n" +
            "Rest,,,,,,\n");

        Assert.Equal(2, result.Imported);
        Assert.Empty(result.Errors);
        var plan = _db.Tasks.Single(t => t.Title == "Plan");
        Assert.Equal((1, 2, 1), (plan.CreatedById, plan.AssigneeId, plan.CategoryId));
        Assert.Equal(TaskPriority.High, plan.Priority);
        Assert.Equal(TaskItemStatus.InProgress, plan.Status);
        Assert.Equal(new DateOnly(2027, 1, 11), plan.DueDate);
        var rest = _db.Tasks.Single(t => t.Title == "Rest");
        Assert.Equal((TaskPriority.Medium, TaskItemStatus.Pending), (rest.Priority, rest.Status));
        Assert.Equal([1, 2], Assert.Single(_notifier.Calls));
    }

    [Theory]
    [InlineData(",,,,,,", "Title")]
    [InlineData("A,,Urgent,,,,", "Priority")]
    [InlineData("A,,1,,,,", "Priority")]
    [InlineData("A,,,Done,,,", "Status")]
    [InlineData("A,,,,11/01/2027,,", "DueDate")]
    [InlineData("A,,,,,Nowhere,", "category")]
    [InlineData("A,,,,,,Nobody", "does not exist")]
    [InlineData("A,,,,,,Twin", "More than one")]
    public async Task Import_SkipsAndReportsAnInvalidRow(string row, string message)
    {
        var result = await ImportAsync(
            $"Title,Description,Priority,Status,DueDate,Category,Assignee\nGood,,,,,,\n{row}\n");

        Assert.Equal(1, result.Imported);
        var error = Assert.Single(result.Errors);
        Assert.Equal(3, error.Row);
        Assert.Contains(message, error.Message);
    }

    [Fact]
    public async Task Import_WithNothingValid_SavesAndNotifiesNothing()
    {
        var result = await ImportAsync($"Title,Description\nA,{new string('x', 2001)}\n");

        Assert.Equal(0, result.Imported);
        Assert.Empty(_db.Tasks);
        Assert.Empty(_notifier.Calls);
    }

    public void Dispose()
    {
        _db.Dispose();
        _database.Dispose();
    }
}
