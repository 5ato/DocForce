using DocForce.Domain.Common;

namespace DocForce.Domain.Entities;

public class MemberRole : BaseAuditableEntity
{
    public Guid MemberId { get; }
    public Guid RoleId { get; }

    public Member? Member { get; }
    public Role? Role { get; }

    private MemberRole() { }

    private MemberRole(Guid memberId, Guid roleId)
    {
        Id = Guid.CreateVersion7();
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;

        MemberId = memberId;
        RoleId = roleId;
    }

    public static Result<MemberRole> Create(Guid memberId, Guid roleId)
    {
        return new MemberRole(memberId, roleId);
    }
}
