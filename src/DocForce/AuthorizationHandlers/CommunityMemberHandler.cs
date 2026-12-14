using DocForce.API.Extensions;
using DocForce.Domain.Communities;
using Microsoft.AspNetCore.Authorization;

namespace DocForce.API.AuthorizationHandlers;


public class CommunityMemberRequirement : IAuthorizationRequirement;
public class CommunityMemberHandler : AuthorizationHandler<CommunityMemberRequirement>
{
    private readonly IHttpContextAccessor _accessor;
    private readonly ICommunityRepository _communityRepository;

    public CommunityMemberHandler(
        IHttpContextAccessor accessor,
        ICommunityRepository memberRepository)
    {
        _accessor = accessor;
        _communityRepository = memberRepository;
    }

    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, CommunityMemberRequirement requirement)
    {
        var httpContext = _accessor.HttpContext;
        if (httpContext == null) return;

        var routeValues = httpContext.Request.RouteValues;
        var userId = httpContext.User.GetUserId();

        if (routeValues.TryGetValue("communityId", out var rawCommunityId)
            && Guid.TryParse(rawCommunityId?.ToString(), out var communityId))
        {
            var isMember = await _communityRepository.ExistsMember(userId, communityId);
            if (isMember)
                context.Succeed(requirement);
            return;
        }
        else if (routeValues.TryGetValue("documentId", out var rawDocumentId)
            && Guid.TryParse(rawDocumentId?.ToString(), out var documentId))
        {
            var isMember = await _communityRepository.ExistsMemberForDocument(userId, documentId);
            if (isMember)
                context.Succeed(requirement);
            return;
        }
    }
}
