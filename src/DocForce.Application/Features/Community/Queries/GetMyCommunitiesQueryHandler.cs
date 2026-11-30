using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.DTOs.Common;
using DocForce.Application.DTOs.Community;
using DocForce.Application.Interfaces.Repositories;
using DocForce.Domain.Common;
using DocForce.Share;

namespace DocForce.Application.Features.Community.Queries;

public record GetMyCommunitiesQuery(
    Guid OwnerId,
    int Page = 1,
    int PageSize = 20) : IRequest<Result<PagedResult<CommunityDTO>>>;

public class GetMyCommunitiesQueryHandler : IRequestHandler<GetMyCommunitiesQuery, Result<PagedResult<CommunityDTO>>>
{
    private readonly ICommunityRepository _communityRepository;
    
    public GetMyCommunitiesQueryHandler(ICommunityRepository communityRepository)
    {
        _communityRepository = communityRepository;
    }

    public async ValueTask<Result<PagedResult<CommunityDTO>>> Handle(GetMyCommunitiesQuery request, CancellationToken cancellationToken = default)
    {
        var pageNumber = request.Page < 1 ? 1 : request.Page;
        var pageSize = request.PageSize switch
        {
            < 1 => 10,
            > Constants.MaxPageSize => Constants.MaxPageSize,
            _ => request.PageSize
        };

        return await _communityRepository.GetAllByOwnerId(request.OwnerId, pageNumber, pageSize, cancellationToken);
    }
}
