namespace DocForce.Domain.Proposals;

public interface IProposalRepository
{
    Task<Proposal?> GetProposalById(Guid id, CancellationToken cancellationToken = default);
    Task<Guid?> GetCommunityIdByProposalId(Guid proposalId, CancellationToken cancellationToken = default);
    Task<List<Proposal>> ListOpenByDocument(Guid documentId, CancellationToken cancellationToken = default);
    Task<List<Proposal>> ListOpenByVoter(Guid userId, CancellationToken cancellationToken = default);
    Task<bool> IsAuthor(Guid proposalId, Guid authorid, CancellationToken cancellationToken = default);
    Task<bool> IsActiveAuthor(Guid proposalId, Guid authorId, CancellationToken cancellationToken = default);
    Task AddAsync(Proposal proposal, CancellationToken cancellationToken = default);
}
