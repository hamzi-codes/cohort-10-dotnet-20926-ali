using Microsoft.EntityFrameworkCore;
using TaskManagement.Api.Dtos;
using TaskManagement.Api.Entities;

namespace TaskManagement.Api.Services;

/// <summary>The visibility rule and the list filters, shared by the list and the export.</summary>
internal static class TaskQueries
{
    /// <summary>Admins see every task; others see tasks they created or are assigned to.</summary>
    public static IQueryable<TaskItem> VisibleTo(this IQueryable<TaskItem> tasks, Caller caller)
    {
        ArgumentNullException.ThrowIfNull(caller);

        return caller.IsAdmin
            ? tasks
            : tasks.Where(t => t.CreatedById == caller.Id || t.AssigneeId == caller.Id);
    }

    public static IQueryable<TaskItem> Matching(this IQueryable<TaskItem> tasks, TaskQuery query)
    {
        ArgumentNullException.ThrowIfNull(query);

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

    public static IOrderedQueryable<TaskItem> InListOrder(this IQueryable<TaskItem> tasks) => tasks
        .OrderBy(t => t.DueDate == null)
        .ThenBy(t => t.DueDate)
        .ThenBy(t => t.Id);

    // Typed wildcards are searched for as ordinary characters.
    private static string EscapeLike(string text) => text
        .Replace("\\", "\\\\")
        .Replace("%", "\\%")
        .Replace("_", "\\_")
        .Replace("[", "\\[");
}
