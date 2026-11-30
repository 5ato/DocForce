using DocForce.Domain.Common;
using DocForce.Share;

namespace DocForce.Domain.Errors.Domain;

public class RoleError : BaseError
{
    public RoleError(string code, string description, ErrorType errorType) : base(code, description, errorType)
    {
    }

    public static RoleError NameTooLong() => new(
        "Role.Name.TooLong",
        $"Name must not exceed {Constants.RoleNameMaxLength} characters",
        ErrorType.BadRequest);

    public static RoleError NameRequired() => new(
        "Role.Name.Required",
        "Name is required",
        ErrorType.BadRequest);
}
