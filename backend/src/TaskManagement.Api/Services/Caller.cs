namespace TaskManagement.Api.Services;

/// <summary>The signed-in user a service call is made for.</summary>
public record Caller(int Id, bool IsAdmin);
