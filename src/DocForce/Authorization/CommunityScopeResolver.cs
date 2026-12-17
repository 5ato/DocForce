using DocForce.Domain.Documents;
using DocForce.Domain.Proposals;
using Microsoft.AspNetCore.Routing;

namespace DocForce.API.Authorization;

public sealed class CommunityScopeResolver(
    IHttpContextAccessor httpContextAccessor,
    IDocumentRepository documentRepository,
    IProposalRepository proposalRepository) : ICommunityScopeResolver
{
    public async Task<Guid?> ResolveCommunityIdAsync(
        ResourceScope scope,
        CancellationToken cancellationToken = default)
    {
        var routeValues = httpContextAccessor.HttpContext?.Request.RouteValues;
        if (routeValues is null)
            return null;

        return scope switch
        {
            ResourceScope.Community => GetGuid(routeValues, "communityId"),
            ResourceScope.Document => await ResolveDocumentCommunityId(routeValues, cancellationToken),
            ResourceScope.Proposal => await ResolveProposalCommunityId(routeValues, cancellationToken),
            _ => null
        };
    }

    private async Task<Guid?> ResolveDocumentCommunityId(
        RouteValueDictionary routeValues,
        CancellationToken cancellationToken)
    {
        var documentId = GetGuid(routeValues, "documentId");
        if (documentId is null)
            return null;

        return await documentRepository.GetCommunityIdByDocumentId(
            documentId.Value,
            cancellationToken);
    }

    private async Task<Guid?> ResolveProposalCommunityId(
        RouteValueDictionary routeValues,
        CancellationToken cancellationToken)
    {
        var proposalId = GetGuid(routeValues, "proposalId");
        if (proposalId is null)
            return null;

        return await proposalRepository.GetCommunityIdByProposalId(
            proposalId.Value,
            cancellationToken);
    }

    private static Guid? GetGuid(RouteValueDictionary routeValues, string key)
    {
        return routeValues.TryGetValue(key, out var rawValue)
            && Guid.TryParse(rawValue?.ToString(), out var value)
                ? value
                : null;
    }
}
