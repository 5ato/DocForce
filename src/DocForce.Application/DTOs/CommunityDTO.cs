namespace DocForce.Application.DTOs;

#region CommandDTO
public record CommunityCreateRequest(
    string Name);

public record CommunityChangeRequest(
    string Name);

public record ChangeMemberRoleRequest(
    Guid RoleId);
#endregion

#region QueryDTO
public sealed record CommunitySearchItemDTO(
    Guid Id,
    string Name,
    UserRefDTO Owner,
    int MembersCount,
    bool IsMember);

public sealed record CommunityListItemDTO(
    Guid Id,
    string Name,
    UserRefDTO Owner,
    int MembersCount,
    RoleRefDTO MyRole,
    bool IsOwner);

public sealed record CommunityDetailDTO(
    Guid Id,
    string Name,
    UserRefDTO Owner,
    DateTime CreatedAt,
    int MembersCount,
    MyMembershipDTO MyMembership);

public sealed record MyMembershipDTO(
    Guid MemberId,
    DateTime JoinedAt,
    bool IsOwner,
    RoleRefDTO Role,
    IReadOnlyList<string> Permissions);

public sealed record MemberListItemDTO(
    Guid MemberId,
    UserRefDTO User,
    RoleRefDTO Role,
    bool IsOwner,
    DateTime JoinedAt);

public sealed record RoleListItemDTO(
    Guid Id,
    string Name,
    bool IsSystem,
    IReadOnlyList<string> Permissions);
#endregion
