using DocForce.UnitTests.Domain.Fixtures;
using FluentAssertions;

namespace DocForce.UnitTests.Domain.Tests.Users;

public class UserRefreshRotationTests
{
    [Fact]
    public void Rotation_RevokeOld_AddNew_OldCannotBeRevokedAgain_BR03()
    {
        var user = UserTestData.CreateValid();
        var oldToken = UserTestData.CreateValidToken(user);

        // ротация: старый отзывается, выдаётся новый
        user.RevokeRefreshToken(oldToken.Token).IsSuccess.Should().BeTrue();
        var newToken = UserTestData.CreateValidToken(user);

        oldToken.IsRevoked.Should().BeTrue();
        newToken.IsRevoked.Should().BeFalse();

        // повторное предъявление старого — ошибка
        user.RevokeRefreshToken(oldToken.Token).IsFailure.Should().BeTrue();
    }

    [Fact]
    public void Rotation_MultipleSessions_IndependentlyRevocable()
    {
        var user = UserTestData.CreateValid();
        var session1 = UserTestData.CreateValidToken(user);
        var session2 = UserTestData.CreateValidToken(user);

        user.RevokeRefreshToken(session1.Token);

        session1.IsRevoked.Should().BeTrue();
        session2.IsRevoked.Should().BeFalse("выход в одной сессии не трогает другую");
    }
}
