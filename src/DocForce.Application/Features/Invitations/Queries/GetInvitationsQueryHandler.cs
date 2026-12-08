using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.DTOs.Common;
using DocForce.Application.DTOs.Invitation;
using DocForce.Application.Interfaces.Services;
using DocForce.Share;

namespace DocForce.Application.Features.Invitations.Queries;

public record GetInvitationsQuery(
    Guid CommunityId,
    int Page = 1,
    int PageSize = 20) : IRequest<PagedResult<InvitationDTO>>;

public class GetInvitationsQueryHandler : IRequestHandler<GetInvitationsQuery, PagedResult<InvitationDTO>>
{
    private readonly IReadInvitationService _readInvitationService;

    public GetInvitationsQueryHandler(IReadInvitationService readInvitationService)
    {
        _readInvitationService = readInvitationService;
    }

    public async ValueTask<PagedResult<InvitationDTO>> Handle(GetInvitationsQuery request, CancellationToken cancellationToken = default)
    {
        int page = request.Page < 1 ? 1 : request.Page;
        int pageSize = request.PageSize switch
        {
            < 1 => 20,
            > Constants.MaxPageSize => Constants.MaxPageSize,
            _ => request.PageSize
        };

        return await _readInvitationService.GetInvitationsInCommunity(
            request.CommunityId, page, pageSize, cancellationToken);
    }
}
