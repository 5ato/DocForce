using DocForce.API.Extensions;
using DocForce.Application.Interfaces.Repositories;
using Microsoft.AspNetCore.Authorization;

namespace DocForce.API.AuthorizationHandlers;


public class CommunityMemberRequirement : IAuthorizationRequirement;
public class CommunityMemberHandler : AuthorizationHandler<CommunityMemberRequirement>
{
    private readonly IHttpContextAccessor _accessor;
    private readonly IMemberRepository _memberRepository;

    public CommunityMemberHandler(
        IHttpContextAccessor accessor,
        IMemberRepository memberRepository)
    {
        _accessor = accessor;
        _memberRepository = memberRepository;
    }

    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, CommunityMemberRequirement requirement)
    {
        var httpContext = _accessor.HttpContext;
        if (httpContext == null) return;

        var routeValues = httpContext.Request.RouteValues;
        if (!routeValues.TryGetValue("communityId", out var rawCommunityId) ||
            !Guid.TryParse(rawCommunityId?.ToString(), out var communityId))
            return;

        var userId = httpContext.User.GetUserId();

        var isMember = await _memberRepository.ExistsAsync(userId, communityId);
        if (isMember)
            context.Succeed(requirement);
    }
}
