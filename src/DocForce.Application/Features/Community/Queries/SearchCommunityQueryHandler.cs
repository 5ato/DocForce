using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.DTOs;
using DocForce.Application.Interfaces.Services;
using DocForce.Share;

namespace DocForce.Application.Features.Community.Queries;

public record class SearchCommunityQuery(
    string? Search,
    Guid UserId,
    int Page = 1,
    int PageSize = 20) : IRequest<PagedResult<CommunitySearchItemDTO>>;

public class SearchCommunityQueryHandler : IRequestHandler<SearchCommunityQuery, PagedResult<CommunitySearchItemDTO>>
{
    private readonly IReadCommunityService _readCommunityService;

    public SearchCommunityQueryHandler(IReadCommunityService readCommunityService)
    {
        _readCommunityService = readCommunityService;
    }

    public async ValueTask<PagedResult<CommunitySearchItemDTO>> Handle(
        SearchCommunityQuery request, 
        CancellationToken cancellationToken = default)
    {
        var pageNumber = request.Page < 1 ? 1 : request.Page;
        var pageSize = request.PageSize switch
        {
            < 1 => 10,
            > Constants.MaxPageSize => Constants.MaxPageSize,
            _ => request.PageSize
        };

        return await _readCommunityService.Search(request.Search, request.UserId, pageNumber, pageSize, cancellationToken);
    }
}
