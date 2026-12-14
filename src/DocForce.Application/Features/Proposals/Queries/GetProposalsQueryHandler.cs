using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.DTOs.Common;
using DocForce.Application.DTOs.Proposal;
using DocForce.Application.Interfaces.Services;
using DocForce.Domain.Proposals;
using DocForce.Share;

namespace DocForce.Application.Features.Proposals.Queries;

public record GetProposalsQuery(
    Guid DocumentId,
    Guid UserId,
    ProposalStatus? Status,
    int Page = 1,
    int PageSize = 20) : IRequest<PagedResult<ProposalListItemDTO>>;

public class GetProposalsQueryHandler : IRequestHandler<GetProposalsQuery, PagedResult<ProposalListItemDTO>>
{
    private readonly IReadProposalService _readProposalService;

    public GetProposalsQueryHandler(IReadProposalService readProposalService)
    {
        _readProposalService = readProposalService;
    }

    public async ValueTask<PagedResult<ProposalListItemDTO>> Handle(GetProposalsQuery request, CancellationToken cancellationToken = default)
    {
        int page = request.Page < 1 ? 1 : request.Page;
        int pageSize = request.PageSize switch
        {
            < 1 => 20,
            > Constants.MaxPageSize => Constants.MaxPageSize,
            _ => request.PageSize
        };

        return await _readProposalService.GetProposals(
            request.DocumentId, request.UserId, request.Status, page, pageSize, cancellationToken);
    }
}
