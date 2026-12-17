using DocForce.Application.DTOs;
using DocForce.Domain.Proposals;

namespace DocForce.Application.Interfaces.Services;

public interface IReadProposalService
{
    Task<PagedResult<MyProposalListItemDTO>> GetAllMyProposals(
        int page, int pageSize, Guid authorId, ProposalStatus? status = null, Guid? communityId = null, CancellationToken cancellationToken = default);

    Task<PagedResult<PendingVoteListItemDTO>> GetAllWaitingMyVote(
        Guid userId, int page, int pageSize, Guid? communityId = null, CancellationToken cancellationToken = default);

    Task<PagedResult<ProposalListItemDTO>> GetProposals(
        Guid documentId, Guid userId, ProposalStatus? status, int page, int pageSize, CancellationToken cancellationToken = default);

    Task<ProposalDetailDTO?> GetProposalById(Guid id, Guid userId, CancellationToken cancellationToken = default);
}
