using DocForce.Domain.Common;
using DocForce.Share;

namespace DocForce.Domain.Users;

public class UserError : BaseError
{
    public UserError(string code, string description, ErrorType errorType) : base(code, description, errorType)
    {
    }

    public static UserError NotSamePassword() => new(
        "User.Password.NotTheSame",
        $"The password must match the one entered the second time.",
        ErrorType.BadRequest);

    public static UserError UsernameTooLong() => new(
        "User.Name.TooLong",
        $"Name must not exceed {Constants.UsernameMaxLength} characters",
        ErrorType.BadRequest);

    public static UserError UsernameTooShort() => new(
        "User.Name.TooShort",
        $"Name must not small {Constants.UsernameMinLength} characters",
        ErrorType.BadRequest);

    public static UserError NameRequired() => new(
        "User.Name.Required",
        "Name is required",
        ErrorType.BadRequest);
}
