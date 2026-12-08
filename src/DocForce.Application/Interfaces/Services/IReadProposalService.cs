using DocForce.Application.DTOs.Common;
using DocForce.Application.DTOs.Proposal;
using DocForce.Domain.Proposals;

namespace DocForce.Application.Interfaces.Services;

public interface IReadProposalService
{
    Task<PagedResult<ProposalListItemDTO>> GetProposals(
        Guid documentId, ProposalStatus? status, int page, int pageSize, CancellationToken cancellationToken = default);

    Task<ProposalDetailDTO?> GetProposalById(Guid id, CancellationToken cancellationToken = default);
}
