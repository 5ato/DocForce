using DocForce.API.Extensions;
using DocForce.Application.Interfaces.Repositories;
using Microsoft.AspNetCore.Authorization;

namespace DocForce.API.AuthorizationHandlers;

public class OwnerCommunityRequirement : IAuthorizationRequirement;

public class OwnerCommunityHandler : AuthorizationHandler<OwnerCommunityRequirement>
{
    private readonly IHttpContextAccessor _accessor;
    private readonly ICommunityRepository _communityRepository;
    public OwnerCommunityHandler(IHttpContextAccessor accessor, ICommunityRepository communityRepository)
    {
        _accessor = accessor;
        _communityRepository = communityRepository;
    }

    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, OwnerCommunityRequirement requirement)
    {
        var httpContext = _accessor.HttpContext;
        if (httpContext == null) return;

        var routeValues = httpContext.Request.RouteValues;
        if (!routeValues.TryGetValue("communityId", out var rawCommunityId) ||
            !Guid.TryParse(rawCommunityId?.ToString(), out var communityId))
            return;

        var userId = httpContext.User.GetUserId();
        var community = await _communityRepository.GetById(communityId, httpContext.RequestAborted);
        if (community == null || community.OwnerId != userId)
            return;

        context.Succeed(requirement);
    }
}
