using DocForce.Domain.Common;
using DocForce.Domain.Errors.Domain;
using DocForce.Share;

namespace DocForce.Domain.Entities;

public class Community : BaseAuditableEntity
{
    public string Name { get; private set; } = string.Empty;
    public Guid OwnerId { get; private set; }

    public User? Owner { get; private set; }
    public IList<Member> Members { get; private set; } = [];
    public IList<Role> Roles { get; private set; } = [];
    public IList<Document> Documents { get; private set; } = [];

    private Community() { }

    private Community(string name, Guid ownerId)
    {
        Id = Guid.CreateVersion7();
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;

        Name = name;
        OwnerId = ownerId;
    }

    public Result<Member> AddMember(Guid userId)
    {
        if (Members.Any(m => m.UserId == userId))
            return Result.Failure<Member>(CommunityError.AlreadyMember(userId));

        if (Members.Count >= Constants.CommunityMaxMembers)
            return Result.Failure<Member>(CommunityError.MembersOverflow());

        var memberResult = Member.Create(userId, Id);

        if (memberResult.IsFailure)
            return Result.Failure<Member>(memberResult.Error!);

        Members.Add(memberResult.Value);
        UpdatedAt = DateTime.UtcNow;

        return memberResult;
    }

    public Result<Role> AddRole(string name)
    {
        if (Roles.Any(r => r.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
            return Result.Failure<Role>(CommunityError.AlreadyRole(name));

        if (Roles.Count >= Constants.CommunityMaxRoles)
            return Result.Failure<Role>(CommunityError.RolesOverflow());

        var roleResult = Role.Create(Id, name);
        if (roleResult.IsFailure)
            return Result.Failure<Role>(roleResult.Error!);

        Roles.Add(roleResult.Value);
        UpdatedAt = DateTime.UtcNow;

        return roleResult;
    }

    public Result ChangeName(string name)
    {
        if (string.IsNullOrEmpty(name))
            return Result.Failure(CommunityError.NameRequired());

        if (name.Length > Constants.CommunityNameMaxLength)
            return Result.Failure(CommunityError.NameTooLong());

        if (name.Length < Constants.CommunityNameMinLength)
            return Result.Failure(CommunityError.NameTooShort());

        Name = name;
        UpdatedAt = DateTime.UtcNow;

        return Result.Success();
    }

    public static Result<Community> Create(string name, Guid ownerId)
    {
        if (string.IsNullOrEmpty(name))
            return Result.Failure<Community>(CommunityError.NameRequired());

        if (name.Length > Constants.CommunityNameMaxLength)
            return Result.Failure<Community>(CommunityError.NameTooLong());

        if (name.Length < Constants.CommunityNameMinLength)
            return Result.Failure<Community>(CommunityError.NameTooShort());

        var community = new Community(name, ownerId);

        var addMemberResult = community.AddMember(ownerId);
        if (addMemberResult.IsFailure)
            return Result.Failure<Community>(addMemberResult.Error!);
        var member = addMemberResult.Value;

        foreach (var (defaultRole, permissionIds) in Role.DefaultRolesToPermissions)
        {
            var roleResult = community.AddRole(defaultRole);
            if (roleResult.IsFailure)
                return Result.Failure<Community>(roleResult.Error!);

            var role = roleResult.Value;

            foreach (var permissionId in permissionIds)
            {
                var assingPermissionResult = role.AssignPermission(permissionId);
                if (assingPermissionResult.IsFailure)
                    return Result.Failure<Community>(assingPermissionResult.Error!);
            }

            if (role.Name.Equals(Role.Maintainer, StringComparison.OrdinalIgnoreCase))
            {
                var assignRoleResult = member.AssignRole(role.Id);
                if (assignRoleResult.IsFailure)
                    return Result.Failure<Community>(assignRoleResult.Error!);
            }
        }

        return community;
    }
}
