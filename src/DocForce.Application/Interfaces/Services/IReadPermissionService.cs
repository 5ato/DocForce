using DocForce.Application.DTOs;

namespace DocForce.Application.Interfaces.Services;

public interface IReadPermissionService
{
    Task<IList<PermissionListItemDTO>> GetAllPermissionFromUserId(Guid communityId, Guid userId, CancellationToken cancellationToken = default);
    Task<PagedResult<PermissionListItemDTO>> GetPermissionsAsync(int page, int pageSize, CancellationToken cancellationToken = default);
}
