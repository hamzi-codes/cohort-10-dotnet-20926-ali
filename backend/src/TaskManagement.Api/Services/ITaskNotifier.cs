namespace TaskManagement.Api.Services;

/// <summary>Tells open browsers that tasks changed, so that they reload them.</summary>
public interface ITaskNotifier
{
    /// <summary>Notifies the given users and every admin.</summary>
    Task TasksChangedAsync(IReadOnlyCollection<int> userIds, CancellationToken cancellationToken = default);
}
