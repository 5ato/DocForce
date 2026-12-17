namespace DocForce.Domain.Communities;

public interface ICommunityRepository
{
    Task<Community?> GetById(Guid id, CancellationToken cancellationToken = default);
    Task<bool> ExistById(Guid id, CancellationToken cancellationToken = default);
    Task<bool> ExistRoleInCommunity(Guid roleId, Guid communityId, CancellationToken cancellationToken = default);
    Task<int> GetCountCommunityPerUser(Guid ownerId, CancellationToken cancellationToken = default);

    Task<IList<Member>> GetMemberCanVote(Guid id, CancellationToken cancellationToken = default);

    Task<bool> HasAnyDocument(Guid id, CancellationToken cancellationToken = default);

    Task<bool> ExistsMemberForDocument(Guid userId, Guid documentId, CancellationToken cancellationToken = default);
    Task<bool> ExistsMember(Guid userId, Guid communityId, CancellationToken cancellationToken = default);
    Task<bool> IsOwner(Guid communityId, Guid userId, CancellationToken cancellationToken = default);
    Task AddMemberAsync(Member member, CancellationToken cancellationToken = default);

    Task AddAsync(Community community, CancellationToken cancellationToken = default);
    Task DeleteAsync(Community community, CancellationToken cancellationToken = default);
}
