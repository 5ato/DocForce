using DocForce.API.Authorization;
using DocForce.API.Extensions;
using DocForce.Domain.Permissions;
using Microsoft.AspNetCore.Authorization;

namespace DocForce.API.AuthorizationHandlers;

public sealed record HasPermissionRequirement(
    string PermissionName,
    ResourceScope Scope) : IAuthorizationRequirement;

public class HasPermissionHandler : AuthorizationHandler<HasPermissionRequirement>
{
    private readonly IHttpContextAccessor _accessor;
    private readonly ICommunityScopeResolver _scopeResolver;
    private readonly IPermissionRepository _permissionRepository;

    public HasPermissionHandler(
        IHttpContextAccessor accessor,
        ICommunityScopeResolver scopeResolver,
        IPermissionRepository permissionRepository)
    {
        _accessor = accessor;
        _scopeResolver = scopeResolver;
        _permissionRepository = permissionRepository;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        HasPermissionRequirement requirement)
    {
        var httpContext = _accessor.HttpContext;
        if (httpContext == null)
            return;

        var communityId = await _scopeResolver.ResolveCommunityIdAsync(
            requirement.Scope,
            httpContext.RequestAborted);

        if (communityId == null)
            return;

        var userId = context.User.GetUserId();

        var hasPermission = await _permissionRepository.HasCommunityPermission(
            userId,
            communityId.Value,
            requirement.PermissionName,
            httpContext.RequestAborted);

        if (hasPermission)
            context.Succeed(requirement);
    }
}
