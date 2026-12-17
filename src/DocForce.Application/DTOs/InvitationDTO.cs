namespace DocForce.Application.DTOs;


#region QueryDTO
public sealed record InvitationListItemDTO(
    Guid Id,
    RoleRefDTO Role,
    UserRefDTO CreatedBy,
    DateTime CreatedAt,
    DateTime? ExpiresAt,
    int? MaxUses,
    int UsedCount);

public sealed record InvitationPreviewDTO(
    Guid CommunityId,
    string CommunityName,
    string RoleName,
    DateTime? ExpiresAt,
    bool AlreadyMember);
#endregion

#region CommandDTO
public record CreateInvitationRequest(
    Guid RoleId,
    DateTime? ExpiresAt,
    int? MaxUses);

public record InvitationTokenResponse(
    string Token);
#endregion
