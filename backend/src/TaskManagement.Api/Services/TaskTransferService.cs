using System.Globalization;
using Microsoft.EntityFrameworkCore;
using TaskManagement.Api.Data;
using TaskManagement.Api.Dtos;
using TaskManagement.Api.Entities;

namespace TaskManagement.Api.Services;

public class TaskTransferService(
    AppDbContext db,
    TimeProvider timeProvider,
    ITaskNotifier notifier,
    ILogger<TaskTransferService> logger) : ITaskTransferService
{
    public async Task<byte[]> ExportAsync(Caller caller, TaskQuery query, CancellationToken cancellationToken = default)
    {
        var tasks = await db.Tasks
            .VisibleTo(caller)
            .Matching(query)
            .InListOrder()
            .AsNoTracking()
            .Select(t => new
            {
                t.Title,
                t.Description,
                t.Priority,
                t.Status,
                t.DueDate,
                Category = t.Category != null ? t.Category.Name : null,
                Assignee = t.Assignee != null ? t.Assignee.FullName : null
            })
            .ToListAsync(cancellationToken);

        logger.LogInformation("User {UserId} exported {Count} tasks", caller.Id, tasks.Count);
        return await TaskCsv.WriteAsync(tasks.Select(t => new TaskCsvRow(
            t.Title,
            t.Description ?? "",
            t.Priority.ToString(),
            t.Status.ToString(),
            t.DueDate?.ToString(TaskCsv.DateFormat, CultureInfo.InvariantCulture) ?? "",
            t.Category ?? "",
            t.Assignee ?? "")));
    }

    public async Task<ImportResult> ImportAsync(Caller caller, Stream csv, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(caller);
        var rows = await TaskCsv.ReadAsync(csv, cancellationToken);

        var categories = (await db.Categories.AsNoTracking()
                .Select(c => new { c.Id, c.Name })
                .ToListAsync(cancellationToken))
            .ToLookup(c => c.Name, c => c.Id, StringComparer.OrdinalIgnoreCase);
        var users = (await db.Users.AsNoTracking()
                .Select(u => new { u.Id, u.FullName })
                .ToListAsync(cancellationToken))
            .ToLookup(u => u.FullName, u => u.Id, StringComparer.OrdinalIgnoreCase);

        var errors = new List<ImportError>();
        var tasks = new List<TaskItem>();
        var now = timeProvider.GetUtcNow().UtcDateTime;

        for (var index = 0; index < rows.Count; index++)
        {
            var (task, error) = ToTask(rows[index], categories, users);
            if (task is null)
            {
                errors.Add(new ImportError(index + 2, error));
                continue;
            }

            task.CreatedById = caller.Id;
            task.CreatedAt = now;
            tasks.Add(task);
        }

        if (tasks.Count > 0)
        {
            db.Tasks.AddRange(tasks);
            await db.SaveChangesAsync(cancellationToken);

            int[] involved = [caller.Id, .. tasks.Select(t => t.AssigneeId).OfType<int>()];
            await notifier.TasksChangedAsync([.. involved.Distinct()], CancellationToken.None);
        }

        logger.LogInformation("User {UserId} imported {Count} tasks, {Skipped} rows skipped",
            caller.Id, tasks.Count, errors.Count);
        return new ImportResult(tasks.Count, errors);
    }

    private static (TaskItem? Task, string Error) ToTask(
        TaskCsvRow row, ILookup<string, int> categories, ILookup<string, int> users)
    {
        if (row.Title.Length is 0 or > 200)
        {
            return (null, "Title is required, up to 200 characters.");
        }

        if (row.Description.Length > 2000)
        {
            return (null, "Description is longer than 2000 characters.");
        }

        if (!TryParseName(row.Priority, TaskPriority.Medium, out var priority))
        {
            return (null, $"Priority must be one of: {string.Join(", ", Enum.GetNames<TaskPriority>())}.");
        }

        if (!TryParseName(row.Status, TaskItemStatus.Pending, out var status))
        {
            return (null, $"Status must be one of: {string.Join(", ", Enum.GetNames<TaskItemStatus>())}.");
        }

        DateOnly? dueDate = null;
        if (row.DueDate.Length > 0)
        {
            if (!DateOnly.TryParseExact(row.DueDate, TaskCsv.DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            {
                return (null, "DueDate must look like 2027-01-31.");
            }

            dueDate = date;
        }

        int? categoryId = null;
        if (row.Category.Length > 0)
        {
            if (!categories[row.Category].Any())
            {
                return (null, "The category does not exist.");
            }

            categoryId = categories[row.Category].First();
        }

        int? assigneeId = null;
        if (row.Assignee.Length > 0)
        {
            var matches = users[row.Assignee].Take(2).ToList();
            if (matches.Count != 1)
            {
                return (null, matches.Count == 0
                    ? "The assignee does not exist."
                    : "More than one user has the assignee's name.");
            }

            assigneeId = matches[0];
        }

        var task = new TaskItem
        {
            Title = row.Title,
            Description = row.Description.Length > 0 ? row.Description : null,
            Priority = priority,
            Status = status,
            DueDate = dueDate,
            CategoryId = categoryId,
            AssigneeId = assigneeId
        };
        return (task, "");
    }

    // Accepts a name such as "InProgress" or "In progress", never a number.
    private static bool TryParseName<TEnum>(string text, TEnum fallback, out TEnum value)
        where TEnum : struct, Enum
    {
        value = fallback;
        if (text.Length == 0)
        {
            return true;
        }

        var name = Enum.GetNames<TEnum>().FirstOrDefault(
            n => n.Equals(text.Replace(" ", ""), StringComparison.OrdinalIgnoreCase));
        if (name is null)
        {
            return false;
        }

        value = Enum.Parse<TEnum>(name);
        return true;
    }
}
