using TaskManagement.Api.Services;

namespace TaskManagement.Api.Tests.Infrastructure;

/// <summary>Records who would have been told about a change.</summary>
public sealed class FakeNotifier : ITaskNotifier
{
    public List<IReadOnlyCollection<int>> Calls { get; } = [];

    public Task TasksChangedAsync(IReadOnlyCollection<int> userIds, CancellationToken cancellationToken = default)
    {
        Calls.Add(userIds);
        return Task.CompletedTask;
    }
}
