using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.DTOs.Common;
using DocForce.Application.DTOs.Proposal;
using DocForce.Application.Interfaces.Services;
using DocForce.Share;

namespace DocForce.Application.Features.Proposals.Queries;

public record GetAllMyWaitingVoteQuery(
    Guid UserId,
    Guid? CommunityId,
    int Page = 1,
    int PageSize = 20) : IRequest<PagedResult<WaitingVoteDetailListItemDTO>>;

public class GetAllMyWaitingVoteQueryHandler : IRequestHandler<GetAllMyWaitingVoteQuery, PagedResult<WaitingVoteDetailListItemDTO>>
{
    private readonly IReadProposalService _readProposalRepository;

    public GetAllMyWaitingVoteQueryHandler(IReadProposalService readProposalRepository)
    {
        _readProposalRepository = readProposalRepository;
    }

    public async ValueTask<PagedResult<WaitingVoteDetailListItemDTO>> Handle(GetAllMyWaitingVoteQuery request, CancellationToken cancellationToken = default)
    {
        var page = request.Page < 1 ? 1 : request.Page;
        var pageSize = request.PageSize switch
        {
            < Constants.MinPageSize => 20,
            > Constants.MaxPageSize => Constants.MaxPageSize,
            _ => request.PageSize
        };

        return await _readProposalRepository.GetAllWaitingMyVote(request.UserId, page, pageSize, request.CommunityId, cancellationToken);
    }
}
