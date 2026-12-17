namespace DocForce.API.Authorization;

public interface ICommunityScopeResolver
{
    Task<Guid?> ResolveCommunityIdAsync(
        ResourceScope scope,
        CancellationToken cancellationToken = default);
}
