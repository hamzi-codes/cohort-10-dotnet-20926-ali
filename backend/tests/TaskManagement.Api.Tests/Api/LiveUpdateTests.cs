using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
using TaskManagement.Api.Tests.Infrastructure;

namespace TaskManagement.Api.Tests.Api;

[Collection(ApiCollection.Name)]
public class LiveUpdateTests(ApiFactory factory)
{
    private async Task<(HttpClient Client, string Token, int UserId)> SignUpAsync(string email)
    {
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/register",
            new { fullName = "Live User", email, password = "Passw0rd!" });
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var token = body.GetProperty("token").GetString()!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return (client, token, body.GetProperty("userId").GetInt32());
    }

    private async Task<(HubConnection Connection, Task Changed)> ListenAsync(string token)
    {
        var connection = new HubConnectionBuilder()
            .WithUrl(new Uri(factory.Server.BaseAddress, "/hubs/tasks"), options =>
            {
                options.HttpMessageHandlerFactory = _ => factory.Server.CreateHandler();
                options.Transports = HttpTransportType.LongPolling;
                options.AccessTokenProvider = () => Task.FromResult<string?>(token);
            })
            .Build();
        var changed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.On("tasksChanged", () => changed.TrySetResult());
        await connection.StartAsync();
        return (connection, changed.Task);
    }

    [Fact]
    public async Task Hub_TakesTheTokenFromTheQuery_AsBrowsersSendIt()
    {
        var (_, token, _) = await SignUpAsync("query-token@example.com");
        var client = factory.CreateClient();

        var without = await client.PostAsync("/hubs/tasks/negotiate?negotiateVersion=1", null);
        var with = await client.PostAsync($"/hubs/tasks/negotiate?negotiateVersion=1&access_token={token}", null);
        var elsewhere = await client.GetAsync($"/api/tasks?access_token={token}");

        Assert.Equal(HttpStatusCode.Unauthorized, without.StatusCode);
        Assert.Equal(HttpStatusCode.OK, with.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, elsewhere.StatusCode);
    }

    [Fact]
    public async Task NewTask_IsAnnouncedToItsAssigneeButNotToOthers()
    {
        var (creator, _, _) = await SignUpAsync("live-creator@example.com");
        var (_, assigneeToken, assigneeId) = await SignUpAsync("live-assignee@example.com");
        var (_, strangerToken, _) = await SignUpAsync("live-stranger@example.com");
        var assignee = await ListenAsync(assigneeToken);
        var stranger = await ListenAsync(strangerToken);
        await using var first = assignee.Connection;
        await using var second = stranger.Connection;
        // The server registers a connection just after the handshake.
        await Task.Delay(TimeSpan.FromMilliseconds(500));

        var response = await creator.PostAsJsonAsync("/api/tasks", new { title = "Live", assigneeId });
        response.EnsureSuccessStatusCode();

        await assignee.Changed.WaitAsync(TimeSpan.FromSeconds(10));
        await Task.Delay(TimeSpan.FromMilliseconds(500));
        Assert.False(stranger.Changed.IsCompleted);
    }
}
