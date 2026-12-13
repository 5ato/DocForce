using DocForce.Application.Interfaces;
using DocForce.Application.Interfaces.Services;
using DocForce.Domain.Users;
using NSubstitute;

namespace DocForce.UnitTests.Application.Base;

public abstract class AuthHandlerTestBase
{
    protected readonly IUserRepository UserRepository = Substitute.For<IUserRepository>();
    protected readonly IUnitOfWork UnitOfWork = Substitute.For<IUnitOfWork>();
    protected readonly IJwtTokenService JwtTokenService = Substitute.For<IJwtTokenService>();
    protected readonly IPasswordHasher PasswordHasher = Substitute.For<IPasswordHasher>();

    protected const string AccessToken = "access-token";
    protected const string RawRefreshToken = "raw-refresh-token";
    protected const string PasswordHash = "hashed-password";

    protected AuthHandlerTestBase()
    {
        JwtTokenService.GenerateAccessToken(Arg.Any<User>()).Returns(AccessToken);
        JwtTokenService.GenerateRefreshToken(Arg.Any<Guid>())
            .Returns(ci => new RefreshToken(RawRefreshToken, DateTime.UtcNow.AddDays(7), ci.Arg<Guid>()));
        PasswordHasher.HashPassword(Arg.Any<string>()).Returns(PasswordHash);
    }

    /// <summary>Создаёт валидного пользователя с одним активным refresh-токеном.</summary>
    protected static (User user, RefreshToken token) CreateUserWithToken(
        string username = "alice",
        string rawToken = RawRefreshToken)
    {
        var user = User.Create(username, PasswordHash).Value;
        var token = new RefreshToken(rawToken, DateTime.UtcNow.AddDays(7), user.Id);
        user.AddRefreshToken(token);
        return (user, token);
    }
}
