using DocForce.Domain.Common;
using DocForce.Domain.Common.Errors;
using DocForce.Share;

namespace DocForce.Domain.Invitations;

public class Invitation : BaseAuditableEntity
{
    public Guid CommunityId { get; private set; }
    public Guid RoleId { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public int? MaxUses { get; private set; } // null - безлимит
    public int UsedCount { get; private set; } = 0;
    public DateTime? RevokedAt { get; private set; }
    public Guid CreatedBy { get; private set; }

    private Invitation() { }

    public bool IsValid => RevokedAt == null && (MaxUses == null || UsedCount < MaxUses) && ExpiresAt > DateTime.UtcNow;

    private Invitation(Guid communityId, Guid roleId, DateTime? expiresAt, int? maxUses, Guid createdBy)
    {
        var now = DateTime.UtcNow;

        Id = Guid.CreateVersion7();
        CreatedAt = now;
        UpdatedAt = now;

        CommunityId = communityId;
        RoleId = roleId;
        ExpiresAt = expiresAt ?? now.AddDays(Constants.DefaultExpiresInDays);
        MaxUses = maxUses;
        UsedCount = 0;
        CreatedBy = createdBy;
    }

    public Result Use()
    {
        if (!IsValid)
            return Result.Failure(new ConflictError("Invitation.Unauthorized", "This invitationn already revoked or expired"));

        UsedCount++;
        UpdatedAt = DateTime.UtcNow;

        return Result.Success();
    }

    public Result Revoke()
    {
        if (!IsValid)
            return Result.Failure(new ConflictError("Invitation.Unauthorized", "This invitationn already revoked or expired"));

        RevokedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;

        return Result.Success();
    }

    public static Result<Invitation> Create(
        Guid communityId, 
        Guid roleId, 
        DateTime? expiresAt, 
        int? maxUses, 
        Guid createdBy)
    {
        if (expiresAt != null && expiresAt <= DateTime.UtcNow)
            return Result.Failure<Invitation>(InvitationError.IncorrectExpiresAt());
        if (maxUses != null && maxUses <= 0)
            return Result.Failure<Invitation>(InvitationError.IncorrectMaxUses());

        var invitation = new Invitation(communityId, roleId, expiresAt, maxUses, createdBy);
        return Result.Success(invitation);
    }
}