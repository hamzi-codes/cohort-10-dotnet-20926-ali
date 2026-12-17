using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagement.Api.Auth;
using TaskManagement.Api.Dtos;
using TaskManagement.Api.Services;

namespace TaskManagement.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UsersController(IUserService users) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<UserLookupDto>>> Lookup(CancellationToken cancellationToken) =>
        Ok(await users.LookupAsync(cancellationToken));

    [HttpGet("me")]
    public async Task<ActionResult<UserDto>> Me(CancellationToken cancellationToken) =>
        Ok(await users.GetAsync(User.ToCaller().Id, cancellationToken));

    [HttpGet("manage")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<IReadOnlyList<UserDto>>> Manage(CancellationToken cancellationToken) =>
        Ok(await users.ListAsync(cancellationToken));

    [HttpPut("{id:int}/role")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<UserDto>> ChangeRole(int id, RoleRequest request, CancellationToken cancellationToken) =>
        // [Required] has already rejected a missing role.
        Ok(await users.ChangeRoleAsync(User.ToCaller(), id, request.Role!.Value, cancellationToken));
}
