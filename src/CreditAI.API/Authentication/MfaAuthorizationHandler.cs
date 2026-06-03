using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace CreditAI.API.Authentication;

public sealed class MfaRequirement : IAuthorizationRequirement;

public sealed class MfaAuthorizationHandler : AuthorizationHandler<MfaRequirement>
{
    private readonly AuthenticationOptions _authOptions;

    public MfaAuthorizationHandler(IOptions<AuthenticationOptions> authOptions)
    {
        _authOptions = authOptions.Value;
    }

    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        MfaRequirement requirement)
    {
        if (!_authOptions.IsEntraMode)
        {
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        var amr = context.User.FindFirst("amr")?.Value ?? string.Empty;
        var acr = context.User.FindFirst("acr")?.Value ?? string.Empty;

        if (amr.Contains("mfa", StringComparison.OrdinalIgnoreCase)
            || amr.Contains("otp", StringComparison.OrdinalIgnoreCase)
            || acr is "1" or "2")
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
