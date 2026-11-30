using DocForce.Domain.Common;
using DocForce.Share;

namespace DocForce.Domain.Errors.Domain;

public class UserError : BaseError
{
    public UserError(string code, string description, ErrorType errorType) : base(code, description, errorType)
    {
    }

    public static UserError UsernameTooLong() => new(
        "User.Name.TooLong",
        $"Name must not exceed {Constants.UsernameMaxLength} characters",
        ErrorType.BadRequest);

    public static UserError UsernameTooShort() => new(
        "User.Name.TooShort",
        $"Name must not small {Constants.UsernameMaxLength} characters",
        ErrorType.BadRequest);

    public static UserError NameRequired() => new(
        "User.Name.Required",
        "Name is required",
        ErrorType.BadRequest);
}
