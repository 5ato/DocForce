using DocForce.Application.DTOs.Common;
using DocForce.Application.DTOs.Proposal;
using DocForce.Domain.Proposals;

namespace DocForce.Application.Interfaces.Services;

public interface IReadProposalService
{
    Task<PagedResult<MyProposalDetailListItemDTO>> GetAllMyProposals(
        int page, int pageSize, Guid authorId, ProposalStatus? status = null, Guid? communityId = null, CancellationToken cancellationToken = default);

    Task<PagedResult<WaitingVoteDetailListItemDTO>> GetAllWaitingMyVote(
        Guid userId, int page, int pageSize, Guid? communityId = null, CancellationToken cancellationToken = default);

    Task<PagedResult<ProposalListItemDTO>> GetProposals(
        Guid documentId, Guid userId, ProposalStatus? status, int page, int pageSize, CancellationToken cancellationToken = default);

    Task<ProposalDetailDTO?> GetProposalById(Guid id, CancellationToken cancellationToken = default);
}
