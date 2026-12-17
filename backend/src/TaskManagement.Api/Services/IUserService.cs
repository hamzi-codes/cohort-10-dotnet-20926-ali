using TaskManagement.Api.Dtos;
using TaskManagement.Api.Entities;

namespace TaskManagement.Api.Services;

public interface IUserService
{
    Task<IReadOnlyList<UserLookupDto>> LookupAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UserDto>> ListAsync(CancellationToken cancellationToken = default);
    Task<UserDto> GetAsync(int id, CancellationToken cancellationToken = default);
    Task<UserDto> ChangeRoleAsync(Caller caller, int id, UserRole role, CancellationToken cancellationToken = default);
}
