using TaskManagement.Api.Dtos;

namespace TaskManagement.Api.Services;

/// <summary>Moves tasks to and from CSV files.</summary>
public interface ITaskTransferService
{
    /// <summary>The visible tasks that match the filters; paging does not apply.</summary>
    Task<byte[]> ExportAsync(Caller caller, TaskQuery query, CancellationToken cancellationToken = default);

    /// <summary>Creates a task for each valid row and reports the others.</summary>
    Task<ImportResult> ImportAsync(Caller caller, Stream csv, CancellationToken cancellationToken = default);
}
