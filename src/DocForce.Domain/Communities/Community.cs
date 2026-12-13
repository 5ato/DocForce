using DocForce.Domain.Common;
using DocForce.Domain.Common.Errors;
using DocForce.Domain.Extensions;
using DocForce.Share;

namespace DocForce.Domain.Communities;

public class Community : BaseAuditableEntity
{
    public string Name { get; private set; } = string.Empty;
    public Guid OwnerId { get; private set; }

    private readonly List<Member> _members = [];
    public IReadOnlyList<Member> Members => _members;

    private readonly List<Role> _roles = [];
    public IReadOnlyList<Role> Roles => _roles;

    private Community() { }

    private Community(string name, Guid ownerId)
    {
        Id = Guid.CreateVersion7();
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;

        Name = name;
        OwnerId = ownerId;
    }

    public Result<Member> AddMember(Guid userId, Guid roleId)
    {
        if (_roles.All(r => r.Id != roleId))
            return Result.Failure<Member>(new NotFoundError("Role.NotFound", "Role not founded"));

        var existing = _members.FirstOrDefault(m => m.UserId == userId);

        if (existing is { IsActive: true })
            return Result.Failure<Member>(CommunityError.AlreadyMember(userId));

        if (Members.Count(m => m.IsActive) >= Constants.CommunityMaxMembers)
            return Result.Failure<Member>(CommunityError.MembersOverflow());

        if (existing != null)
        {
            var rejoinResult = existing.Rejoin(roleId);
            if (rejoinResult.IsFailure)
                return Result.Failure<Member>(rejoinResult.Error!);

            UpdatedAt = DateTime.UtcNow;

            return existing;
        }

        var member = Member.Create(userId, Id, roleId);
        _members.Add(member);
        UpdatedAt = DateTime.UtcNow;

        return member;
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

        _roles.Add(roleResult.Value);
        UpdatedAt = DateTime.UtcNow;

        return roleResult;
    }

    public Result ChangeName(string name)
    {
        if (name.IsEmpty())
            return Result.Failure(CommunityError.NameRequired());

        name = name.Trim();

        if (name.Length > Constants.CommunityNameMaxLength)
            return Result.Failure(CommunityError.NameTooLong());

        if (name.Length < Constants.CommunityNameMinLength)
            return Result.Failure(CommunityError.NameTooShort());

        Name = name;
        UpdatedAt = DateTime.UtcNow;

        return Result.Success();
    }

    public Result ChangeMemberRole(Guid newRoleId, Guid memberId)
    {
        if (_roles.All(r => r.Id != newRoleId))
            return Result.Failure(new NotFoundError("Role.NotFound", "Role not founded"));

        var member = _members.FirstOrDefault(m => m.Id == memberId);
        if (member == null)
            return Result.Failure(new NotFoundError("Member.NotFound", "Member not founded"));

        if (member.UserId == OwnerId)
            return Result.Failure(CommunityError.OwnerChangeRole());

        var changeRoleResult = member.ChangeRole(newRoleId);
        if (changeRoleResult.IsFailure)
            return changeRoleResult;

        return Result.Success();
    }

    public Result ExcludeMember(Guid memberId)
    {
        var member = _members.FirstOrDefault(m => m.Id == memberId);
        if (member == null)
            return Result.Failure(new NotFoundError("Member.NotFound", "Member not founded"));

        if (member.UserId == OwnerId)
            return Result.Failure(new ConflictError("Member.Owner.Exclude", "The owner cannot be excluded"));

        var memberExcludeResult = member.Leave();
        if (memberExcludeResult.IsFailure)
            return memberExcludeResult;

        return Result.Success();
    }

    public Result LeaveFromCommunity(Guid userId)
    {
        if (userId == OwnerId)
            return Result.Failure(new ConflictError("Member.Owner.Leave", "The owner cannot be leaved"));

        var member = _members.FirstOrDefault(m => m.UserId == userId);
        if (member == null)
            return Result.Failure(new NotFoundError("Member.NotFound", "Member not founded"));

        var memberExcludeResult = member.Leave();
        if (memberExcludeResult.IsFailure)
            return memberExcludeResult;

        return Result.Success();
    }

    public static Result<Community> Create(string name, Guid ownerId)
    {
        if (name.IsEmpty())
            return Result.Failure<Community>(CommunityError.NameRequired());

        name = name.Trim();

        if (name.Length > Constants.CommunityNameMaxLength)
            return Result.Failure<Community>(CommunityError.NameTooLong());

        if (name.Length < Constants.CommunityNameMinLength)
            return Result.Failure<Community>(CommunityError.NameTooShort());

        var community = new Community(name, ownerId);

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
                var addMemberResult = community.AddMember(ownerId, role.Id);
                if (addMemberResult.IsFailure)
                    return Result.Failure<Community>(addMemberResult.Error!);
            }
        }

        return community;
    }
}
