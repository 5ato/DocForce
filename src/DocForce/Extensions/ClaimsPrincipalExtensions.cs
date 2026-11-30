using System.Security.Claims;

namespace DocForce.API.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirst(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException("UserId claim is missing");

        return Guid.Parse(value.Value);
    }
}
