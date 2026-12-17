using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.DTOs;
using DocForce.Application.Interfaces.Services;
using DocForce.Share;

namespace DocForce.Application.Features.Community.Queries;

public record GetMembersWithRoleQuery(
    Guid CommunityId,
    int Page = 1,
    int PageSize = 20) : IRequest<PagedResult<MemberListItemDTO>>;

public class GetMembersWithRoleQueryHandler : IRequestHandler<GetMembersWithRoleQuery, PagedResult<MemberListItemDTO>>
{
    private readonly IReadCommunityService _readCommunityService;

    public GetMembersWithRoleQueryHandler(IReadCommunityService readCommunityService)
    {
        _readCommunityService = readCommunityService;
    }

    public async ValueTask<PagedResult<MemberListItemDTO>> Handle(GetMembersWithRoleQuery request, CancellationToken cancellationToken = default)
    {
        int page = request.Page < 1 ? 1 : request.Page;
        int pageSize = request.PageSize switch
        {
            < 1 => 20,
            > Constants.MaxPageSize => Constants.MaxPageSize,
            _ => request.PageSize
        };

        return await _readCommunityService.GetAllMembersWithRoleCommunity(request.CommunityId, page, pageSize, cancellationToken);
    }
}
