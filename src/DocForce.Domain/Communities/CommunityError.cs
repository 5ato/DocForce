using DocForce.Domain.Common;
using DocForce.Share;

namespace DocForce.Domain.Communities;

public class CommunityError : BaseError
{
    public CommunityError(string code, string description, ErrorType errorType) : base(code, description, errorType)
    {
    }

    public static CommunityError NameTooLong() => new(
        "Community.Name.TooLong",
        $"Name must not exceed {Constants.CommunityNameMaxLength} characters",
        ErrorType.BadRequest);

    public static CommunityError NameTooShort() => new(
        "Community.Name.ToShort",
        $"Name must not small {Constants.CommunityNameMinLength} characters",
        ErrorType.BadRequest);

    public static CommunityError NameRequired() => new(
        "Community.Name.Required",
        "Name is required",
        ErrorType.BadRequest);

    public static CommunityError AlreadyMember(Guid userId) => new(
        "Community.Members.Already",
        $"This member {userId} already in community",
        ErrorType.BadRequest);

    public static CommunityError AlreadyRole(string name) => new(
        "Community.Roles.Already",
        $"This role {name} already in community",
        ErrorType.BadRequest);

    public static CommunityError MembersOverflow() => new(
        "Community.Members.Overflow",
        "This community members count is overflowed",
        ErrorType.BadRequest);

    public static CommunityError RolesOverflow() => new(
        "Community.Roles.Overflow",
        "This community roles count is overflowed",
        ErrorType.BadRequest);

    public static CommunityError CommunitiesOverflow() => new(
        "Community.Overflow",
        "User cannot create new community, because max count community reach",
        ErrorType.BadRequest);

    public static CommunityError AlreadyOwner() => new(
        "Community.Owner.Already",
        "Owner already yet",
        ErrorType.BadRequest);


    public static CommunityError OwnerChangeRole() => new(
        "Community.Owner.ChangeRole",
        "You cannot change the role of an owner",
        ErrorType.BadRequest);
}
