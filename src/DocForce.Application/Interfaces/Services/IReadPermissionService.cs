using DocForce.Application.DTOs.Common;
using DocForce.Application.DTOs.Permission;

namespace DocForce.Application.Interfaces.Services;

public interface IReadPermissionService
{
    Task<PagedResult<PermissionDTO>> GetPermissionsAsync(int page, int pageSize, CancellationToken cancellationToken = default);
}
