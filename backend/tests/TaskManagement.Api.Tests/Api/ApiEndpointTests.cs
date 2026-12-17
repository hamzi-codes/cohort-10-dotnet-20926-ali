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

        var page = await mine.GetFromJsonAsync<JsonElement>("/api/tasks?search=mi&status=InProgress");
        var tasks = page.GetProperty("items");

        var task = Assert.Single(tasks.EnumerateArray());
        Assert.Equal("Mine", task.GetProperty("title").GetString());
        Assert.Equal("InProgress", task.GetProperty("status").GetString());
        Assert.Equal("High", task.GetProperty("priority").GetString());
    }

    [Fact]
    public async Task Task_CanBeCreatedReadUpdatedAndDeleted()
    {
        var (client, _) = await SignUpAsync("crud@example.com");

        var created = await client.PostAsJsonAsync("/api/tasks",
            new { title = "Draft", priority = "Low", dueDate = "2027-01-11", categoryId = 1 });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var url = created.Headers.Location!.ToString();

        var updated = await client.PutAsJsonAsync(url, new { title = "Final", priority = "High" });
        var moved = await client.PatchAsJsonAsync($"{url}/status", new { status = "Completed" });
        var task = await client.GetFromJsonAsync<JsonElement>(url);
        var deleted = await client.DeleteAsync(url);

        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        Assert.Equal(HttpStatusCode.OK, moved.StatusCode);
        Assert.Equal("Final", task.GetProperty("title").GetString());
        Assert.Equal("Completed", task.GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task Task_OfAnotherUser_IsHiddenAndAssigneeCannotEdit()
    {
        var (owner, _) = await SignUpAsync("boss@example.com");
        var (helper, helperId) = await SignUpAsync("helper@example.com");
        var (stranger, _) = await SignUpAsync("stranger@example.com");
        var created = await owner.PostAsJsonAsync("/api/tasks", new { title = "Shared", assigneeId = helperId });
        var url = created.Headers.Location!.ToString();

        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await helper.DeleteAsync(url)).StatusCode);
    }

    [Theory]
    [InlineData("""{ "title": "   " }""")]
    [InlineData("""{ "title": "x", "priority": "Urgent" }""")]
    [InlineData("""{ "title": "x", "status": 2 }""")]
    [InlineData("""{ "title": "x", "dueDate": "tomorrow" }""")]
    public async Task Create_WithBadInput_ReturnsBadRequest(string json)
    {
        var (client, _) = await SignUpAsync($"{Guid.NewGuid():N}@example.com");

        var response = await client.PostAsync("/api/tasks",
            new StringContent(json, System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("pageSize=101")]
    [InlineData("page=0")]
    [InlineData("status=Done")]
    public async Task List_WithBadQuery_ReturnsBadRequest(string query)
    {
        var (client, _) = await SignUpAsync($"{Guid.NewGuid():N}@example.com");

        var response = await client.GetAsync($"/api/tasks?{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Lookups_ReturnPeopleWithoutPrivateFields()
    {
        var (client, _) = await SignUpAsync("lookup@example.com");

        var users = await client.GetFromJsonAsync<JsonElement>("/api/users");
        var categories = await client.GetFromJsonAsync<JsonElement>("/api/categories");

        Assert.False(users[0].TryGetProperty("email", out _));
        Assert.False(users[0].TryGetProperty("passwordHash", out _));
        Assert.Equal(3, categories.GetArrayLength());
    }
}
