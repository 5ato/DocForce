using DocForce.Domain.Users;
using DocForce.UnitTests.Domain.Fixtures;
using FluentAssertions;

namespace DocForce.UnitTests.Domain.Tests.Users;

public class UserRefreshTokenAddTests
{
    [Fact]
    public void AddRefreshToken_AddsToCollection()
    {
        var user = UserTestData.CreateValid();

        var token = UserTestData.CreateValidToken(user);

        user.RefreshTokens.Should().ContainSingle();
        user.RefreshTokens.Single().Should().BeSameAs(token);
        user.RefreshTokens.Single().UserId.Should().Be(user.Id);
    }

    [Fact]
    public void AddRefreshToken_Multiple_AllStored()
    {
        var user = UserTestData.CreateValid();

        UserTestData.CreateValidToken(user);
        UserTestData.CreateValidToken(user);
        UserTestData.CreateValidToken(user);

        user.RefreshTokens.Should().HaveCount(3);
    }

    [Fact]
    public void AddRefreshToken_NewToken_IsNotRevoked()
    {
        var user = UserTestData.CreateValid();
        var token = UserTestData.CreateValidToken(user);

        token.IsRevoked.Should().BeFalse();
        token.RevokedAt.Should().BeNull();
        token.IsExpired.Should().BeFalse();
    }

    [Fact]
    public void AddRefreshToken_WithForeignUserId_IsAcceptedByAggregate()
    {
        var user = UserTestData.CreateValid();
        var foreignUserId = Guid.CreateVersion7();
        var token = new RefreshToken("raw", DateTime.UtcNow.AddDays(1), foreignUserId);

        var result = user.AddRefreshToken(token);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("RefreshToken.Unauthorized");
    }
}
