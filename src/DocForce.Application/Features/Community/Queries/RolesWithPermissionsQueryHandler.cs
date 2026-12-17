using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.DTOs;
using DocForce.Application.Interfaces.Services;
using DocForce.Share;

namespace DocForce.Application.Features.Community.Queries;

public record RolesWithPermissionsQuery(
    Guid CommunityId,
    int Page = 1,
    int PageSize = 20) : IRequest<PagedResult<RoleListItemDTO>>;

public class RolesWithPermissionsQueryHandler : IRequestHandler<RolesWithPermissionsQuery, PagedResult<RoleListItemDTO>>
{
    private readonly IReadCommunityService _readCommunityService;

    public RolesWithPermissionsQueryHandler(IReadCommunityService readCommunityService)
    {
        _readCommunityService = readCommunityService;
    }

    public async ValueTask<PagedResult<RoleListItemDTO>> Handle(RolesWithPermissionsQuery request, CancellationToken cancellationToken = default)
    {
        var pageNumber = request.Page < 1 ? 1 : request.Page;
        var pageSize = request.PageSize switch
        {
            < 1 => 10,
            > Constants.MaxPageSize => Constants.MaxPageSize,
            _ => request.PageSize
        };

        return await _readCommunityService.GetAllRolesWithPermissions(
            request.CommunityId, pageNumber, pageSize, cancellationToken);
    }
}
