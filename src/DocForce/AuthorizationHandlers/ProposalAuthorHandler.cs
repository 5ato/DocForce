using DocForce.API.Extensions;
using DocForce.Domain.Proposals;
using Microsoft.AspNetCore.Authorization;

namespace DocForce.API.AuthorizationHandlers;

public class ProposalAuthorRequirement : IAuthorizationRequirement;

public class ProposalAuthorHandler : AuthorizationHandler<ProposalAuthorRequirement>
{
    private readonly IProposalRepository _proposalRepository;
    private readonly IHttpContextAccessor _accessor;

    public ProposalAuthorHandler(IProposalRepository proposalRepository, IHttpContextAccessor accessor)
    {
        _proposalRepository = proposalRepository;
        _accessor = accessor;
    }

    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, ProposalAuthorRequirement requirement)
    {
        var httpContext = _accessor.HttpContext;
        if (httpContext == null) return;

        var routeValues = httpContext.Request.RouteValues;
        if (!routeValues.TryGetValue("proposalId", out var rawProposalId) ||
            !Guid.TryParse(rawProposalId?.ToString(), out var proposalId))
            return;

        var userId = httpContext.User.GetUserId();

        var isAuthor = await _proposalRepository.IsAuthor(proposalId, userId, httpContext.RequestAborted);
        if (isAuthor)
            context.Succeed(requirement);
    }
}
