using System.Security.Claims;
using TaskManagement.Api.Exceptions;
using TaskManagement.Api.Services;

namespace TaskManagement.Api.Auth;

public static class ClaimsPrincipalExtensions
{
    public static Caller ToCaller(this ClaimsPrincipal principal)
    {
        ArgumentNullException.ThrowIfNull(principal);

        return int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? new Caller(id, principal.IsInRole(Roles.Admin))
            : throw new UnauthorizedAppException("The token has no user id.");
    }
}
