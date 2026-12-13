using DocForce.API.Extensions;
using DocForce.Domain.Communities;
using DocForce.Domain.Permissions;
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

        var userId = httpContext.User.GetUserId();

        if (routeValues.TryGetValue("communityId", out var rawCommunityId) 
            && Guid.TryParse(rawCommunityId?.ToString(), out var communityId))
        {
            await HandleCommunityPermission(context, requirement, httpContext, userId, communityId);
            return;
        }
        else if (routeValues.TryGetValue("documentId", out var rawDocumentId) 
            && Guid.TryParse(rawDocumentId?.ToString(), out var documentId))
        {
            await HandleDocumentPermission(context, requirement, httpContext, userId, documentId);
            return;
        }
    }

    private async Task HandleCommunityPermission(
        AuthorizationHandlerContext context, 
        HasPermissionRequirement requirement, 
        HttpContext httpContext,
        Guid userId,
        Guid communityId)
    {
        var hasPermission = await _permissionRepository.HasCommunityPermission(
            userId,
            communityId,
            requirement.PermissionName,
            httpContext.RequestAborted);

        if (hasPermission)
            context.Succeed(requirement);
    }

    private async Task HandleDocumentPermission(
        AuthorizationHandlerContext context,
        HasPermissionRequirement requirement,
        HttpContext httpContext,
        Guid userId,
        Guid documentId)
    {
        var hasPermission = await _permissionRepository.HasDocumentPermission(
            userId,
            documentId,
            requirement.PermissionName,
            httpContext.RequestAborted);

        if (hasPermission)
            context.Succeed(requirement);
    }
}
