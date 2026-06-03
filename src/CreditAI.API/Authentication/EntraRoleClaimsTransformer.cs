using System.Security.Claims;
using CreditAI.Application.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace CreditAI.API.Authentication;

internal static class EntraRoleClaimsTransformer
{
    private static readonly string[] RoleClaimTypes =
    [
        "roles",
        ClaimTypes.Role,
        "http://schemas.microsoft.com/ws/2008/06/identity/claims/role"
    ];

    public static Task NormalizeRolesAsync(TokenValidatedContext context)
    {
        if (context.Principal?.Identity is not ClaimsIdentity identity)
            return Task.CompletedTask;

        var existingRoles = identity.FindAll("roles").Select(c => c.Value).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var claimType in RoleClaimTypes)
        {
            foreach (var claim in identity.FindAll(claimType))
            {
                MapRoleClaim(identity, existingRoles, claim.Value);
            }
        }

        return Task.CompletedTask;
    }

    private static void MapRoleClaim(ClaimsIdentity identity, HashSet<string> existingRoles, string rawRole)
    {
        var mapped = CreditAiRoles.EntraAppRoleAliases.TryGetValue(rawRole, out var alias)
            ? alias
            : rawRole;

        if (existingRoles.Add(mapped))
            identity.AddClaim(new Claim("roles", mapped));

        if (!string.Equals(rawRole, mapped, StringComparison.OrdinalIgnoreCase) && existingRoles.Add(rawRole))
            identity.AddClaim(new Claim("roles", rawRole));
    }
}
