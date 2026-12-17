using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using TaskManagement.Api.Auth;

namespace TaskManagement.Api.Hubs;

/// <summary>Live update connection. The server only sends; clients call nothing.</summary>
[Authorize]
public class TaskHub : Hub
{
    public const string Path = "/hubs/tasks";
    public const string AdminGroup = "admins";

    public override async Task OnConnectedAsync()
    {
        if (Context.User?.IsInRole(Roles.Admin) == true)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, AdminGroup, Context.ConnectionAborted);
        }

        await base.OnConnectedAsync();
    }
}
