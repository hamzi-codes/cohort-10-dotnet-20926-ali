using System.ComponentModel.DataAnnotations;

namespace TaskManagement.Api.Dtos;

public record CategoryDto(int Id, string Name, string? Description);

public record CategoryRequest(
    [Required, StringLength(50)] string Name,
    [StringLength(250)] string? Description = null);
