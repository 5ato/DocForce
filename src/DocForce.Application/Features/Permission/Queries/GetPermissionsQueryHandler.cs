using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.DTOs.Common;
using DocForce.Application.DTOs.Permission;
using DocForce.Application.Interfaces.Services;
using DocForce.Share;

namespace DocForce.Application.Features.Permission.Queries;

public record GetPermissionsQuery(
    int Page = 1,
    int PageSize = 20) : IRequest<PagedResult<PermissionDTO>>;

public class GetPermissionsQueryHandler : IRequestHandler<GetPermissionsQuery, PagedResult<PermissionDTO>>
{
    private readonly IReadPermissionService _readPermissionService;

    public GetPermissionsQueryHandler(IReadPermissionService readPermissionService)
    {
        _readPermissionService = readPermissionService;
    }

    public async ValueTask<PagedResult<PermissionDTO>> Handle(GetPermissionsQuery request, CancellationToken cancellationToken = default)
    {
        var pageNumber = request.Page < 1 ? 1 : request.Page;
        var pageSize = request.PageSize switch
        {
            < 1 => 20,
            > Constants.MaxPageSize => Constants.MaxPageSize,
            _ => request.PageSize
        };

        return await _readPermissionService.GetPermissionsAsync(pageNumber, pageSize, cancellationToken);
    }
}
