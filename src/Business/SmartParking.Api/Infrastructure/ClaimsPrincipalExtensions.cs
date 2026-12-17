using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using SmartParking.Business.Exceptions;

namespace SmartParking.Api.Infrastructure;

public static class ClaimsPrincipalExtensions
{
    public static int GetUserId(this ClaimsPrincipal principal)
    {
        var raw = principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? principal.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (!int.TryParse(raw, out var userId) || userId <= 0)
        {
            throw new UnauthorizedException("Invalid user identity claim.");
        }

        return userId;
    }

    public static bool IsAdmin(this ClaimsPrincipal principal) =>
        principal.IsInRole("Admin") ||
        string.Equals(principal.FindFirstValue("role"), "Admin", StringComparison.OrdinalIgnoreCase);
}
