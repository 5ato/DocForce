using DocForce.Domain.Common;
using DocForce.Domain.Common.Errors;

namespace DocForce.Domain.Communities;

public class Member : BaseAuditableEntity
{
    public Guid UserId { get; private set; }
    public Guid CommunityId { get; private set; }
    public Guid RoleId { get; private set; }
    public DateTime? LeftAt { get; private set; }

    public bool IsActive => LeftAt == null;

    public Role? Role { get; private set; }

    private Member() { }

    private Member(Guid userId, Guid communityId, Guid roleId)
    {
        Id = Guid.CreateVersion7();
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;

        UserId = userId;
        CommunityId = communityId;
        RoleId = roleId;
    }

    public Result ChangeRole(Guid roleId)
    {
        if (!IsActive)
            return Result.Failure(new ConflictError("Member.NotActive", "Member has left the community"));

        if (RoleId == roleId)
            return Result.Success();

        RoleId = roleId;
        UpdatedAt = DateTime.UtcNow;

        return Result.Success();
    }

    public Result Leave()
    {
        if (!IsActive)
            return Result.Failure(new ConflictError("Member.NotActive", "Member has already left"));

        LeftAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;

        return Result.Success();
    }

    public Result Rejoin(Guid roleId)
    {
        if (IsActive)
            return Result.Failure(new ConflictError("Member.AlreadyActive", "Member is already active"));

        RoleId = roleId;
        LeftAt = null;
        UpdatedAt = DateTime.UtcNow;

        return Result.Success();
    }

    public static Member Create(Guid userId, Guid communityId, Guid roleId)
    {
        return new Member(userId, communityId, roleId);
    }
}
