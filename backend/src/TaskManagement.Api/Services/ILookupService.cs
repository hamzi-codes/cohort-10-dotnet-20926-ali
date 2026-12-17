using TaskManagement.Api.Dtos;

namespace TaskManagement.Api.Services;

/// <summary>Lists used to fill the task form.</summary>
public interface ILookupService
{
    Task<IReadOnlyList<UserLookupDto>> UsersAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CategoryDto>> CategoriesAsync(CancellationToken cancellationToken = default);
}
