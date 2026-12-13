using DocForce.Domain.Common;
using DocForce.Domain.Common.Errors;
using DocForce.Domain.Extensions;
using DocForce.Share;

namespace DocForce.Domain.Users;

public class User : AggregateRoot
{
    public string Username { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;

    private readonly List<RefreshToken> _refreshTokens = [];
    public IReadOnlyList<RefreshToken> RefreshTokens => _refreshTokens;

    private User() { }
    private User(string username, string passwordHash)
    {
        Id = Guid.CreateVersion7();
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;

        Username = username;
        PasswordHash = passwordHash;
    }

    public Result SetUsername(string username)
    {
        if (username.IsEmpty())
            return Result.Failure(UserError.NameRequired());

        username = username.Trim();

        if (username.Length > Constants.UsernameMaxLength)
            return Result.Failure(UserError.UsernameTooLong());

        if (username.Length < Constants.UsernameMinLength)
            return Result.Failure(UserError.UsernameTooShort());

        Username = username;
        UpdatedAt = DateTime.UtcNow;

        return Result.Success();
    }

    public Result RevokeRefreshToken(string rawToken)
    {
        var existing = _refreshTokens.FirstOrDefault(r => r.Token == rawToken);
        if (existing == null)
            return Result.Failure(new UnauthorizedError("RefreshToken.Unauthorized", "Invalid refresh token"));

        if (existing.IsRevoked || existing.IsExpired)
            return Result.Failure(new UnauthorizedError("RefreshToken.Unauthorized", "This refresh token already revoked or expired"));

        existing.RevokeToken();

        return Result.Success();
    }

    public Result AddRefreshToken(RefreshToken refreshToken)
    {
        if (refreshToken.UserId != Id)
            return Result.Failure(new UnauthorizedError("RefreshToken.Unauthorized", "Is not yours"));

        _refreshTokens.Add(refreshToken);
        return Result.Success();
    }

    public static Result<User> Create(string username, string passwordHash)
    {
        if (username.IsEmpty())
            return Result.Failure<User>(UserError.NameRequired());

        username = username.Trim();

        if (username.Length > Constants.UsernameMaxLength)
            return Result.Failure<User>(UserError.UsernameTooLong());

        if (username.Length < Constants.UsernameMinLength)
            return Result.Failure<User>(UserError.UsernameTooShort());

        return new User(username, passwordHash);
    }
}
