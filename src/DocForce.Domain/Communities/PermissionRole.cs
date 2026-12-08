using DocForce.Domain.Common;

namespace DocForce.Domain.Communities;

public class PermissionRole : BaseAuditableEntity
{
    public Guid PermissionId { get; }
    public Guid RoleId { get; }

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
