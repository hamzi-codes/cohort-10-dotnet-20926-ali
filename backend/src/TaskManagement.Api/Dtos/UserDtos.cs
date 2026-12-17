using System.ComponentModel.DataAnnotations;
using TaskManagement.Api.Entities;

namespace TaskManagement.Api.Dtos;

/// <summary>The little that any signed-in user may know about another.</summary>
public record UserLookupDto(int Id, string FullName);

public record UserDto(int Id, string FullName, string Email, UserRole Role, DateTime CreatedAt);

public record RoleRequest([Required] UserRole? Role);
