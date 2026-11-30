using DocForce.Domain.Common;

namespace DocForce.Domain.Entities;

public class PermissionRole : BaseAuditableEntity
{
    public Guid PermissionId { get; }
    public Guid RoleId { get; }

    public Permission? Permission { get;}
    public Role? Role { get; }

    private PermissionRole() { }

    private PermissionRole(Guid permissionId, Guid roleId)
    {
        Id = Guid.CreateVersion7();
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;

        PermissionId = permissionId;
        RoleId = roleId;
    }

    public static Result<PermissionRole> Create(Guid permissionId, Guid roleId)
    {
        return new PermissionRole(permissionId, roleId);
    }
}
