using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.DTOs.Common;
using DocForce.Application.DTOs.Community;
using DocForce.Application.Interfaces.Services;
using DocForce.Share;

namespace DocForce.Application.Features.Community.Queries;

public record class SearchCommunityQuery(
    string? Search,
    int Page = 1,
    int PageSize = 20) : IRequest<PagedResult<CommunitySearchListItem>>;

public class SearchCommunityQueryHandler : IRequestHandler<SearchCommunityQuery, PagedResult<CommunitySearchListItem>>
{
    private readonly IReadCommunityService _readCommunityService;

    public SearchCommunityQueryHandler(IReadCommunityService readCommunityService)
    {
        _readCommunityService = readCommunityService;
    }

    public async ValueTask<PagedResult<CommunitySearchListItem>> Handle(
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

        return await _readCommunityService.Search(request.Search, pageNumber, pageSize, cancellationToken);
    }
}
