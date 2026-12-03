using DocForce.Domain.Common;

namespace DocForce.Domain.Entities;

public class Member : BaseAuditableEntity
{
    public Guid UserId { get; }
    public Guid CommunityId { get; }
    public DateTime? LeftAt { get; }

    public User? User { get; }
    public Community? Community { get; }
    public IList<MemberRole> MemberRoles { get; } = [];

    private Member() { }

    private Member(Guid userId, Guid communityId)
    {
        Id = Guid.CreateVersion7();
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;

        UserId = userId;
        CommunityId = communityId;
    }

    public Result AssignRole(Guid roleId)
    {
        if (MemberRoles.Any(mr => mr.MemberId == Id && mr.RoleId == roleId))
            return Result.Success();

        var memberRoleResult = MemberRole.Create(Id, roleId);
        if (memberRoleResult.IsFailure)
            return memberRoleResult;

        MemberRoles.Add(memberRoleResult.Value);
        UpdatedAt = DateTime.UtcNow;

        return Result.Success();
    }

    public static Result<Member> Create(Guid userId, Guid communityId)
    {
        return new Member(userId, communityId);
    }
}
