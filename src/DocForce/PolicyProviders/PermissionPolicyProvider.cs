using DocForce.API.Authorization;
using DocForce.API.AuthorizationHandlers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace DocForce.API.PolicyProviders;

public class PermissionPolicyProvider : DefaultAuthorizationPolicyProvider
{
    public PermissionPolicyProvider(IOptions<AuthorizationOptions> options) : base(options)
    {
    }

    public const string Prefix = "permission:";

    public override Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        if (!policyName.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
            return base.GetPolicyAsync(policyName);

        var payload = policyName[Prefix.Length..];
        var separatorIndex = payload.IndexOf(':');

        if (separatorIndex <= 0 || separatorIndex == payload.Length - 1)
            return Task.FromResult<AuthorizationPolicy?>(null);

        if (!Enum.TryParse<ResourceScope>(
                payload[..separatorIndex],
                ignoreCase: true,
                out var scope))
        {
            return Task.FromResult<AuthorizationPolicy?>(null);
        }

        var permissionName = payload[(separatorIndex + 1)..];

        var policy = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .AddRequirements(new HasPermissionRequirement(permissionName, scope))
            .Build();

        return Task.FromResult<AuthorizationPolicy?>(policy);
    }
}
