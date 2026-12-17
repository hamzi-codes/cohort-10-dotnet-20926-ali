using System.Globalization;
using Microsoft.AspNetCore.SignalR;
using TaskManagement.Api.Services;

namespace TaskManagement.Api.Hubs;

/// <summary>
/// Sends "tasksChanged" without any task data: each browser reloads through the API,
/// which applies the usual permission rules.
/// </summary>
public class SignalRTaskNotifier(IHubContext<TaskHub> hub, ILogger<SignalRTaskNotifier> logger) : ITaskNotifier
{
    public const string Event = "tasksChanged";

    public async Task TasksChangedAsync(IReadOnlyCollection<int> userIds, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(userIds);

        try
        {
            var users = userIds.Select(id => id.ToString(CultureInfo.InvariantCulture)).ToList();
            await hub.Clients.Users(users).SendAsync(Event, cancellationToken);
            await hub.Clients.Group(TaskHub.AdminGroup).SendAsync(Event, cancellationToken);
        }
        catch (Exception ex)
        {
            // The change is already saved; a missed live update must not fail the request.
            logger.LogWarning(ex, "Could not send a live task update");
        }
    }
}
