using DocForce.UnitTests.Domain.Fixtures;
using FluentAssertions;

namespace DocForce.UnitTests.Domain.Tests.Invitations;

public class InvitationUseTests
{
    [Fact]
    public void Use_ValidInvitation_IncrementsUsedCount_BR22()
    {
        var invitation = InvitationTestData.CreateValid(maxUses: 3);

        var result = invitation.Use();

        result.IsSuccess.Should().BeTrue();
        invitation.UsedCount.Should().Be(1);
    }

    [Fact]
    public void Use_Unlimited_CanBeUsedRepeatedly()
    {
        var invitation = InvitationTestData.CreateValid(maxUses: null);

        for (var i = 0; i < 10; i++)
            invitation.Use().IsSuccess.Should().BeTrue();

        invitation.UsedCount.Should().Be(10);
        invitation.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Use_UpToMaxUses_SucceedsAndThenFails_BR21()
    {
        var invitation = InvitationTestData.CreateValid(maxUses: 2);

        invitation.Use().IsSuccess.Should().BeTrue();
        invitation.Use().IsSuccess.Should().BeTrue();

        var third = invitation.Use();

        third.IsFailure.Should().BeTrue();
        third.Error!.Code.Should().Be("Invitation.NotValid");
        invitation.UsedCount.Should().Be(2, "счётчик не должен расти за пределы MaxUses");
        invitation.IsValid.Should().BeFalse("BR-21: UsedCount >= MaxUses → недействительно");
    }

    [Fact]
    public void Use_Revoked_Fails_BR21()
    {
        var invitation = InvitationTestData.CreateValid();
        invitation.Revoke().IsSuccess.Should().BeTrue();

        var result = invitation.Use();

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Invitation.NotValid");
        invitation.UsedCount.Should().Be(0);
    }

    [Fact]
    public void Use_Expired_Fails_BR21()
    {
        var invitation = InvitationTestData.CreateExpired();

        var result = invitation.Use();

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Invitation.NotValid");
        invitation.UsedCount.Should().Be(0);
    }

    [Fact]
    public void Use_UpdatesTimestamp()
    {
        var invitation = InvitationTestData.CreateValid();
        var before = invitation.UpdatedAt;

        invitation.Use();

        invitation.UpdatedAt.Should().BeOnOrAfter(before);
    }
}
