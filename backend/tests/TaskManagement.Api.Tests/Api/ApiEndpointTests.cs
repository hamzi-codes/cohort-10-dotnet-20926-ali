using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using TaskManagement.Api.Data;
using TaskManagement.Api.Entities;
using TaskManagement.Api.Tests.Infrastructure;

namespace TaskManagement.Api.Tests.Api;

[Collection(ApiCollection.Name)]
public class ApiEndpointTests(ApiFactory factory)
{
    private static object NewUser(string email) => new { fullName = "Jane Doe", email, password = "Passw0rd!" };

    private async Task<(HttpClient Client, int UserId)> SignUpAsync(string email)
    {
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/register", NewUser(email));
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", body.GetProperty("token").GetString());
        return (client, body.GetProperty("userId").GetInt32());
    }

    [Fact]
    public async Task Register_Twice_ReturnsConflict()
    {
        var client = factory.CreateClient();

        var first = await client.PostAsJsonAsync("/api/auth/register", NewUser("twice@example.com"));
        var second = await client.PostAsJsonAsync("/api/auth/register", NewUser("twice@example.com"));

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Register_WithInvalidInput_ReturnsFieldErrors()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/auth/register",
            new { fullName = "J", email = "not-an-email", password = "short" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(body.GetProperty("errors").EnumerateObject().Count() >= 3);
    }

    [Theory]
    [InlineData("/api/tasks")]
    [InlineData("/api/tasks/summary")]
    public async Task TaskEndpoints_WithoutToken_ReturnUnauthorized(string url)
    {
        var response = await factory.CreateClient().GetAsync(url);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task TaskList_ReturnsOnlyOwnTasks_WithEnumNames()
    {
        var (mine, myId) = await SignUpAsync("owner@example.com");
        var (_, otherId) = await SignUpAsync("other@example.com");
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Tasks.Add(new TaskItem { Title = "Mine", CreatedById = myId, Status = TaskItemStatus.InProgress, Priority = TaskPriority.High });
            db.Tasks.Add(new TaskItem { Title = "Theirs", CreatedById = otherId });
            await db.SaveChangesAsync();
        }

        var tasks = await mine.GetFromJsonAsync<JsonElement>("/api/tasks");

        var task = Assert.Single(tasks.EnumerateArray());
        Assert.Equal("Mine", task.GetProperty("title").GetString());
        Assert.Equal("InProgress", task.GetProperty("status").GetString());
        Assert.Equal("High", task.GetProperty("priority").GetString());
    }
}
