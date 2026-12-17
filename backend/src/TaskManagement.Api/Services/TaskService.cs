using Microsoft.EntityFrameworkCore;
using TaskManagement.Api.Data;
using TaskManagement.Api.Dtos;
using TaskManagement.Api.Entities;
using TaskManagement.Api.Exceptions;

namespace TaskManagement.Api.Services;

public class TaskService(AppDbContext db, TimeProvider timeProvider, ILogger<TaskService> logger) : ITaskService
{
    public async Task<PagedResult<TaskSummaryDto>> ListAsync(Caller caller, TaskQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var matches = Filter(Visible(caller).AsNoTracking(), query);
        var total = await matches.CountAsync(cancellationToken);
        var items = await matches
            .OrderBy(t => t.DueDate == null)
            .ThenBy(t => t.DueDate)
            .ThenBy(t => t.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(t => new TaskSummaryDto(
                t.Id, t.Title, t.Priority, t.Status, t.DueDate,
                t.Category != null ? t.Category.Name : null,
                t.AssigneeId,
                t.Assignee != null ? t.Assignee.FullName : null))
            .ToListAsync(cancellationToken);

        return new PagedResult<TaskSummaryDto>(items, total, query.Page, query.PageSize);
    }

    public async Task<DashboardSummaryDto> SummaryAsync(Caller caller, CancellationToken cancellationToken = default)
    {
        var counts = await Visible(caller)
            .GroupBy(t => t.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        int CountOf(TaskItemStatus status) => counts.FirstOrDefault(c => c.Status == status)?.Count ?? 0;

        var pending = CountOf(TaskItemStatus.Pending);
        var inProgress = CountOf(TaskItemStatus.InProgress);
        var completed = CountOf(TaskItemStatus.Completed);
        return new DashboardSummaryDto(pending + inProgress + completed, pending, inProgress, completed);
    }

    public async Task<TaskDetailDto> GetAsync(Caller caller, int id, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(caller);

        return await Visible(caller)
            .AsNoTracking()
            .Where(t => t.Id == id)
            .Select(t => new TaskDetailDto(
                t.Id, t.Title, t.Description, t.Priority, t.Status, t.DueDate,
                t.CategoryId,
                t.Category != null ? t.Category.Name : null,
                t.AssigneeId,
                t.Assignee != null ? t.Assignee.FullName : null,
                t.CreatedById,
                t.CreatedBy!.FullName,
                t.CreatedAt, t.UpdatedAt,
                caller.IsAdmin || t.CreatedById == caller.Id))
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw NotFound(id);
    }

    public async Task<TaskDetailDto> CreateAsync(Caller caller, TaskRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(caller);
        ArgumentNullException.ThrowIfNull(request);
        await CheckReferencesAsync(request, cancellationToken);

        var task = new TaskItem
        {
            Title = request.Title.Trim(),
            CreatedById = caller.Id,
            CreatedAt = Now()
        };
        Apply(task, request);
        db.Tasks.Add(task);
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("User {UserId} created task {TaskId}", caller.Id, task.Id);
        return await GetAsync(caller, task.Id, cancellationToken);
    }

    public async Task<TaskDetailDto> UpdateAsync(Caller caller, int id, TaskRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var task = await FindOwnedAsync(caller, id, cancellationToken);
        await CheckReferencesAsync(request, cancellationToken);

        Apply(task, request);
        task.UpdatedAt = Now();
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("User {UserId} updated task {TaskId}", caller.Id, id);
        return await GetAsync(caller, id, cancellationToken);
    }

    public async Task<TaskDetailDto> ChangeStatusAsync(Caller caller, int id, TaskItemStatus status, CancellationToken cancellationToken = default)
    {
        var task = await FindVisibleAsync(caller, id, cancellationToken);

        task.Status = status;
        task.UpdatedAt = Now();
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("User {UserId} moved task {TaskId} to {Status}", caller.Id, id, status);
        return await GetAsync(caller, id, cancellationToken);
    }

    public async Task DeleteAsync(Caller caller, int id, CancellationToken cancellationToken = default)
    {
        var task = await FindOwnedAsync(caller, id, cancellationToken);

        db.Tasks.Remove(task);
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("User {UserId} deleted task {TaskId}", caller.Id, id);
    }

    /// <summary>Admins see every task; others see tasks they created or are assigned to.</summary>
    private IQueryable<TaskItem> Visible(Caller caller)
    {
        ArgumentNullException.ThrowIfNull(caller);

        return caller.IsAdmin
            ? db.Tasks
            : db.Tasks.Where(t => t.CreatedById == caller.Id || t.AssigneeId == caller.Id);
    }

    private static IQueryable<TaskItem> Filter(IQueryable<TaskItem> tasks, TaskQuery query)
    {
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{EscapeLike(query.Search.Trim())}%";
            tasks = tasks.Where(t => EF.Functions.Like(t.Title, pattern, "\\")
                || (t.Description != null && EF.Functions.Like(t.Description, pattern, "\\")));
        }

        if (query.Status is { } status)
        {
            tasks = tasks.Where(t => t.Status == status);
        }

        if (query.Priority is { } priority)
        {
            tasks = tasks.Where(t => t.Priority == priority);
        }

        if (query.CategoryId is { } categoryId)
        {
            tasks = tasks.Where(t => t.CategoryId == categoryId);
        }

        if (query.AssigneeId is { } assigneeId)
        {
            tasks = tasks.Where(t => t.AssigneeId == assigneeId);
        }

        return tasks;
    }

    // Typed wildcards are searched for as ordinary characters.
    private static string EscapeLike(string text) => text
        .Replace("\\", "\\\\")
        .Replace("%", "\\%")
        .Replace("_", "\\_")
        .Replace("[", "\\[");

    // A task the caller cannot see is reported as missing, so its existence is not revealed.
    private async Task<TaskItem> FindVisibleAsync(Caller caller, int id, CancellationToken cancellationToken) =>
        await Visible(caller).SingleOrDefaultAsync(t => t.Id == id, cancellationToken) ?? throw NotFound(id);

    private async Task<TaskItem> FindOwnedAsync(Caller caller, int id, CancellationToken cancellationToken)
    {
        var task = await FindVisibleAsync(caller, id, cancellationToken);
        return caller.IsAdmin || task.CreatedById == caller.Id
            ? task
            : throw new ForbiddenException("Only the task creator or an admin can do this.");
    }

    private async Task CheckReferencesAsync(TaskRequest request, CancellationToken cancellationToken)
    {
        if (request.CategoryId is { } categoryId &&
            !await db.Categories.AnyAsync(c => c.Id == categoryId, cancellationToken))
        {
            throw new BadRequestException("The selected category does not exist.");
        }

        if (request.AssigneeId is { } assigneeId &&
            !await db.Users.AnyAsync(u => u.Id == assigneeId, cancellationToken))
        {
            throw new BadRequestException("The selected assignee does not exist.");
        }
    }

    private static void Apply(TaskItem task, TaskRequest request)
    {
        task.Title = request.Title.Trim();
        task.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        task.Priority = request.Priority;
        task.Status = request.Status;
        task.DueDate = request.DueDate;
        task.CategoryId = request.CategoryId;
        task.AssigneeId = request.AssigneeId;
    }

    private DateTime Now() => timeProvider.GetUtcNow().UtcDateTime;

    private static NotFoundException NotFound(int id) => new($"Task {id} was not found.");
}
