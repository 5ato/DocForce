using DocForce.API.Authorization;
using DocForce.API.Extensions;
using DocForce.Domain.Communities;
using Microsoft.AspNetCore.Authorization;

namespace DocForce.API.AuthorizationHandlers;

public sealed record CommunityMemberRequirement(ResourceScope Scope) : IAuthorizationRequirement;

public class CommunityMemberHandler : AuthorizationHandler<CommunityMemberRequirement>
{
    private readonly IHttpContextAccessor _accessor;
    private readonly ICommunityScopeResolver _scopeResolver;
    private readonly ICommunityRepository _communityRepository;

    public CommunityMemberHandler(
        IHttpContextAccessor accessor,
        ICommunityScopeResolver scopeResolver,
        ICommunityRepository communityRepository)
    {
        _accessor = accessor;
        _scopeResolver = scopeResolver;
        _communityRepository = communityRepository;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        CommunityMemberRequirement requirement)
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

        if (await _communityRepository.ExistsMember(
                userId,
                communityId.Value,
                httpContext.RequestAborted))
        {
            context.Succeed(requirement);
        }
    }
}
