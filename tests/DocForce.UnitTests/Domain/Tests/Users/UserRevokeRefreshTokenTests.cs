using DocForce.UnitTests.Domain.Fixtures;
using FluentAssertions;

namespace DocForce.UnitTests.Domain.Tests.Users;

public class UserRevokeRefreshTokenTests
{
    [Fact]
    public void RevokeRefreshToken_ExistingActive_Revokes_BR03()
    {
        var user = UserTestData.CreateValid();
        var token = UserTestData.CreateValidToken(user);

        var result = user.RevokeRefreshToken(token.Token);

        result.IsSuccess.Should().BeTrue();
        token.IsRevoked.Should().BeTrue();
        token.RevokedAt.Should().NotBeNull();
    }

    [Fact]
    public void RevokeRefreshToken_UnknownToken_Fails()
    {
        var user = UserTestData.CreateValid();

        var result = user.RevokeRefreshToken("non-existent");

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("RefreshToken.Unauthorized");
    }

    [Fact]
    public void RevokeRefreshToken_AlreadyRevoked_Fails()
    {
        var user = UserTestData.CreateValid();
        var token = UserTestData.CreateValidToken(user);
        user.RevokeRefreshToken(token.Token);

        var result = user.RevokeRefreshToken(token.Token);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("RefreshToken.Unauthorized");
    }

    [Fact]
    public void RevokeRefreshToken_Expired_Fails()
    {
        var user = UserTestData.CreateValid();
        var expired = UserTestData.CreateExpiredToken(user);
        user.AddRefreshToken(expired);
        Thread.Sleep(100); // даём сроку истечь

        var result = user.RevokeRefreshToken(expired.Token);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("RefreshToken.Unauthorized");
        expired.IsRevoked.Should().BeFalse("просроченный токен не помечается отозванным");
    }

    [Fact]
    public void RevokeRefreshToken_RevokesOnlyMatchingToken()
    {
        var user = UserTestData.CreateValid();
        var t1 = UserTestData.CreateValidToken(user);
        var t2 = UserTestData.CreateValidToken(user);

        user.RevokeRefreshToken(t1.Token);

        t1.IsRevoked.Should().BeTrue();
        t2.IsRevoked.Should().BeFalse();
    }

    [Fact]
    public void RevokeRefreshToken_DoesNotChangeUserUpdatedAt()
    {
        // SetUsername меняет UpdatedAt; RevokeRefreshToken — нет (это про токен, не про юзера).
        // Фиксируем текущее поведение.
        var user = UserTestData.CreateValid();
        var token = UserTestData.CreateValidToken(user);
        var before = user.UpdatedAt;

        user.RevokeRefreshToken(token.Token);

        user.UpdatedAt.Should().Be(before);
    }
}
