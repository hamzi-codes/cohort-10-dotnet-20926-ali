using TaskManagement.Api.Dtos;
using TaskManagement.Api.Entities;

namespace TaskManagement.Api.Services;

/// <summary>Task operations, limited to what the caller may see and change.</summary>
public interface ITaskService
{
    Task<PagedResult<TaskSummaryDto>> ListAsync(Caller caller, TaskQuery query, CancellationToken cancellationToken = default);
    Task<DashboardSummaryDto> SummaryAsync(Caller caller, CancellationToken cancellationToken = default);
    Task<TaskDetailDto> GetAsync(Caller caller, int id, CancellationToken cancellationToken = default);
    Task<TaskDetailDto> CreateAsync(Caller caller, TaskRequest request, CancellationToken cancellationToken = default);
    Task<TaskDetailDto> UpdateAsync(Caller caller, int id, TaskRequest request, CancellationToken cancellationToken = default);
    Task<TaskDetailDto> ChangeStatusAsync(Caller caller, int id, TaskItemStatus status, CancellationToken cancellationToken = default);
    Task DeleteAsync(Caller caller, int id, CancellationToken cancellationToken = default);
}
