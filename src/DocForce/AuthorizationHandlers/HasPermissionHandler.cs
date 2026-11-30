using DocForce.API.Extensions;
using DocForce.Application.Interfaces.Repositories;
using Microsoft.AspNetCore.Authorization;

namespace DocForce.API.AuthorizationHandlers;

public class HasPermissionRequirement(string permissionName) : IAuthorizationRequirement
{
    public string PermissionName { get; set; } = permissionName;
}

public class HasPermissionHandler : AuthorizationHandler<HasPermissionRequirement>
{
    private readonly IHttpContextAccessor _accessor;
    private readonly IPermissionRepository _permissionRepository;

    public HasPermissionHandler(
        IHttpContextAccessor accessor,
        IPermissionRepository permissionRepository)
    {
        _accessor = accessor;
        _permissionRepository = permissionRepository;
    }

    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, HasPermissionRequirement requirement)
    {
        var httpContext = _accessor.HttpContext;
        if (httpContext == null) return;

        var routeValues = httpContext.Request.RouteValues;
        if (!routeValues.TryGetValue("communityId", out var rawCommunityId) ||
            !Guid.TryParse(rawCommunityId?.ToString(), out var communityId))
            return;

        var userId = httpContext.User.GetUserId();

        var hasPermission = await _permissionRepository.HasPermission(
            userId,
            communityId,
            requirement.PermissionName,
            httpContext.RequestAborted);

        if (hasPermission)
            context.Succeed(requirement);
    }
}
