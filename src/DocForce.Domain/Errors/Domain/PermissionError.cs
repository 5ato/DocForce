using DocForce.Domain.Common;

namespace DocForce.Domain.Errors.Domain;

public class PermissionError : BaseError
{
    public PermissionError(string code, string description, ErrorType errorType) : base(code, description, errorType)
    {
    }

    public static PermissionError NameTooLong(int max) => new(
        "Permission.Name.TooLong",
        $"Name must not exceed {max} characters",
        ErrorType.BadRequest);

    public static PermissionError NameRequired() => new(
        "Permission.Name.Required",
        "Name is required",
        ErrorType.BadRequest);
}
