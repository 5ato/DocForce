namespace DocForce.Domain.Common.Errors;

public class UnauthorizedError : BaseError
{
    public UnauthorizedError(string code, string description) : base(code, description, ErrorType.Unauthorized)
    {
    }
}
