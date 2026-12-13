using DocForce.Application.DTOs.Permission;
using DocForce.Application.DTOs.User;

namespace DocForce.Application.DTOs.Community;

public record CommunitySearchListItem(
    Guid Id,
    string Name,
    Guid OwnerId,
    int MembersCount);

public record CommunityCreateRequest(
    string Name);

public record CommunityChangeRequest(
    string Name);

public record CommunityDTO(
    Guid Id,
    string Name,
    Guid OwnerId);

public record MyCommunityDetailDTO(
    Guid CommunityId,
    string Name,
    UserDTO Owner,
    DateTime CreatedAt,
    int MembersCount,
    MembershipDTO MyMembership);

public record MembershipDTO(
    Guid MemberId,
    DateTime JoinedAt,
    bool IsOwner,
    RoleDTO Role,
    IList<PermissionDTO> Permissions);

public record ChangeMemberRoleRequest(
    Guid RoleId);

public record MemberWithRolesDTO(
    Guid Id,
    Guid UserId,
    Guid CommunityId,
    DateTime CreatedAt,
    RoleDTO Role);

public record RoleDTO(
    Guid Id,
    Guid CommunityId,
    string Name);

public record RoleWithPermissionsDTO(
    Guid Id,
    Guid CommunityId,
    string Name,
    IList<PermissionDTO> Permissions);
