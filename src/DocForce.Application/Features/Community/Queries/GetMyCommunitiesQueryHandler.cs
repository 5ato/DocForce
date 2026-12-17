using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.DTOs;
using DocForce.Application.Interfaces.Services;
using DocForce.Domain.Common;
using DocForce.Share;

namespace DocForce.Application.Features.Community.Queries;

public record GetMyCommunitiesQuery(
    Guid UserId,
    int Page = 1,
    int PageSize = 20) : IRequest<Result<PagedResult<CommunityListItemDTO>>>;

public class GetMyCommunitiesQueryHandler : IRequestHandler<GetMyCommunitiesQuery, Result<PagedResult<CommunityListItemDTO>>>
{
    private readonly IReadCommunityService _readCommunityService;
    
    public GetMyCommunitiesQueryHandler(IReadCommunityService readCommunityService)
    {
        _readCommunityService = readCommunityService;
    }

    public async ValueTask<Result<PagedResult<CommunityListItemDTO>>> Handle(GetMyCommunitiesQuery request, CancellationToken cancellationToken = default)
    {
        var pageNumber = request.Page < 1 ? 1 : request.Page;
        var pageSize = request.PageSize switch
        {
            < 1 => 10,
            > Constants.MaxPageSize => Constants.MaxPageSize,
            _ => request.PageSize
        };

        return await _readCommunityService.GetAllByUserId(request.UserId, pageNumber, pageSize, cancellationToken);
    }
}
