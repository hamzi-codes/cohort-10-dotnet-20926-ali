using System.ComponentModel.DataAnnotations;
using TaskManagement.Api.Entities;

namespace TaskManagement.Api.Dtos;

public record TaskSummaryDto(
    int Id,
    string Title,
    TaskPriority Priority,
    TaskItemStatus Status,
    DateOnly? DueDate,
    string? CategoryName,
    int? AssigneeId,
    string? AssigneeName);

public record DashboardSummaryDto(int Total, int Pending, int InProgress, int Completed);

/// <summary>Body of create and update requests.</summary>
public record TaskRequest(
    [Required, StringLength(200)] string Title,
    [StringLength(2000)] string? Description = null,
    TaskPriority Priority = TaskPriority.Medium,
    TaskItemStatus Status = TaskItemStatus.Pending,
    DateOnly? DueDate = null,
    int? CategoryId = null,
    int? AssigneeId = null);

public record TaskStatusRequest([Required] TaskItemStatus? Status);

/// <summary>One task, with what the caller is allowed to do with it.</summary>
public record TaskDetailDto(
    int Id,
    string Title,
    string? Description,
    TaskPriority Priority,
    TaskItemStatus Status,
    DateOnly? DueDate,
    int? CategoryId,
    string? CategoryName,
    int? AssigneeId,
    string? AssigneeName,
    int CreatedById,
    string CreatedByName,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    bool CanEdit);
