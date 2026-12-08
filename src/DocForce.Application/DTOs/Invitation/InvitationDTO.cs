using DocForce.Application.DTOs.Community;
using DocForce.Application.DTOs.User;

namespace DocForce.Application.DTOs.Invitation;

public record InvitationDTO(
    Guid Id,
    Guid CommunityId,
    Guid RoleId,
    DateTime ExpiresAt,
    int? MaxUses,
    int UsedCount,
    DateTime CreatedAt,
    Guid CreatedBy);

public record DetailInvitationDTO(
    Guid Id,
    CommunityDTO Community,
    RoleDTO Role,
    DateTime ExpiresAt,
    int? MaxUses,
    int UsedCount,
    DateTime CreatedAt,
    UserDTO CreatedBy);

public record CreateInvitationRequest(
    Guid RoleId,
    DateTime? ExpiresAt,
    int? MaxUses);

public record InvitationTokenResponse(
    string Token);
