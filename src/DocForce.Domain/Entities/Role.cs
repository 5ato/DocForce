using DocForce.Domain.Common;
using DocForce.Domain.Errors.Domain;
using DocForce.Share;

namespace DocForce.Domain.Entities;

public class Role : BaseAuditableEntity
{
    public const string Reader = "Reader";
    public const string Contributor = "Contributor";
    public const string Maintainer = "Maintainer";

    public static readonly IReadOnlyCollection<string> DefaultRoles = [Reader, Contributor, Maintainer];

    public static readonly IReadOnlyDictionary<string, IReadOnlyList<Guid>> DefaultRolesToPermissions =
        new Dictionary<string, IReadOnlyList<Guid>>(StringComparer.OrdinalIgnoreCase)
        {
            [Maintainer] = [.. Permission.DefaultPermissionIds],
            [Contributor] = [Permission.DocumentCreateId, Permission.DocumentUpdateId, Permission.DocumentReadId],
            [Reader] = [Permission.DocumentReadId],
        };

    public Guid CommunityId { get; }
    public string Name { get; } = string.Empty;

    public Community? Community { get; }
    public IList<MemberRole> MemberRoles { get; } = [];
    public IList<PermissionRole> PermissionRoles { get; } = [];

    private Role() { }

    private Role(Guid communityId, string name)
    {
        Id = Guid.CreateVersion7();
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;

        CommunityId = communityId;
        Name = name;
    }

    public Result AssignPermission(Guid permissionId)
    {
        if (PermissionRoles.Any(pr => pr.PermissionId == permissionId && pr.RoleId == Id))
            return Result.Success();

        var permissionRoleResult = PermissionRole.Create(permissionId, Id);
        if (permissionRoleResult.IsFailure)
            return Result.Failure(permissionRoleResult.Error!);

        PermissionRoles.Add(permissionRoleResult.Value);
        UpdatedAt = DateTime.UtcNow;

        return permissionRoleResult;
    }

    public static Result<Role> Create(Guid communityId, string name)
    {
        if (string.IsNullOrEmpty(name))
            return Result.Failure<Role>(RoleError.NameRequired());

        if (name.Length > Constants.RoleNameMaxLength)
            return Result.Failure<Role>(RoleError.NameTooLong());

        return new Role(communityId, name);
    }
}
