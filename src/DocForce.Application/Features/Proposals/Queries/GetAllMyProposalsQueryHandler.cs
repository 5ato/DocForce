using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.DTOs.Common;
using DocForce.Application.DTOs.Proposal;
using DocForce.Application.Interfaces.Services;
using DocForce.Domain.Proposals;
using DocForce.Share;

namespace DocForce.Application.Features.Proposals.Queries;

public record GetAllMyProposalsQuery(
    Guid AuthorId,
    ProposalStatus? Status = null,
    Guid? CommunityId = null,
    int Page = 1,
    int PageSize = 20) : IRequest<PagedResult<MyProposalDetailListItemDTO>>;

public class GetAllMyProposalsQueryHandler : IRequestHandler<GetAllMyProposalsQuery, PagedResult<MyProposalDetailListItemDTO>>
{
    private readonly IReadProposalService _readProposalService;

    public GetAllMyProposalsQueryHandler(IReadProposalService readProposalService)
    {
        _readProposalService = readProposalService;
    }

    public async ValueTask<PagedResult<MyProposalDetailListItemDTO>> Handle(GetAllMyProposalsQuery request, CancellationToken cancellationToken = default)
    {
        var page = request.Page < 1 ? 1 : request.Page;
        var pageSize = request.PageSize switch
        {
            < Constants.MinPageSize => 20,
            > Constants.MaxPageSize => Constants.MaxPageSize,
            _ => request.PageSize
        };

        return await _readProposalService.GetAllMyProposals(
            page, pageSize, request.AuthorId, request.Status, request.CommunityId, cancellationToken);
    }
}
