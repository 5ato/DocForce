using DocForce.Application.DTOs;

namespace DocForce.Application.Interfaces.Services;

public interface IReadCommunityService
{
    Task<CommunityDetailDTO?> GetMyDetailCommunityById(Guid id, Guid userId, CancellationToken cancellationToken = default);
    Task<PagedResult<CommunityListItemDTO>> GetAllByUserId(Guid userId, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<PagedResult<CommunitySearchItemDTO>> Search(string? name, Guid userId, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<PagedResult<MemberListItemDTO>> GetAllMembersWithRoleCommunity(Guid communityId, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<PagedResult<RoleListItemDTO>> GetAllRolesWithPermissions(Guid communityId, int page, int pageSize, CancellationToken cancellationToken = default);
}
