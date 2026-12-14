using DocForce.Application.DTOs.Common;
using DocForce.Application.DTOs.Community;
using DocForce.Application.DTOs.Permission;

namespace DocForce.Application.Interfaces.Services;

public interface IReadCommunityService
{
    Task<CommunityDTO?> GetById(Guid id, CancellationToken cancellationToken = default);
    Task<MyCommunityDetailDTO?> GetMyDetailCommunityById(Guid id, Guid userId, CancellationToken cancellationToken = default);
    Task<PagedResult<CommunityDTO>> GetAllByOwnerId(Guid ownerId, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<PagedResult<CommunitySearchListItem>> Search(string? name, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<PagedResult<MemberWithRolesDTO>> GetAllMembersWithRoleCommunity(Guid communityId, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<PagedResult<RoleWithPermissionsDTO>> GetAllRolesWithPermissions(Guid communityId, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<int> GetCountCommunityPerUser(Guid ownerId, CancellationToken cancellationToken = default);
}
