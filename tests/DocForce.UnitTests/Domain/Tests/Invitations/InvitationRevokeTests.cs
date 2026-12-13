using DocForce.UnitTests.Domain.Fixtures;
using FluentAssertions;

namespace DocForce.UnitTests.Domain.Tests.Invitations;

public class InvitationRevokeTests
{
    [Fact]
    public void Revoke_ValidInvitation_SetsRevokedAt()
    {
        var invitation = InvitationTestData.CreateValid();

        var result = invitation.Revoke();

        result.IsSuccess.Should().BeTrue();
        invitation.RevokedAt.Should().NotBeNull();
        invitation.IsValid.Should().BeFalse("BR-21: отозванное приглашение недействительно");
    }

    [Fact]
    public void Revoke_PartiallyUsedInvitation_Succeeds()
    {
        var invitation = InvitationTestData.CreateValid(maxUses: 5);
        invitation.Use();

        var result = invitation.Revoke();

        result.IsSuccess.Should().BeTrue();
        invitation.RevokedAt.Should().NotBeNull();
        invitation.UsedCount.Should().Be(1, "уже использованные вступления не откатываются");
    }

    [Fact]
    public void Revoke_AlreadyRevoked_Fails()
    {
        var invitation = InvitationTestData.CreateValid();
        invitation.Revoke();

        var result = invitation.Revoke();

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Invitation.NotValid");
    }

    [Fact]
    public void Revoke_Expired_Fails()
    {
        var invitation = InvitationTestData.CreateExpired();

        var result = invitation.Revoke();

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Invitation.NotValid");
    }

    [Fact]
    public void Revoke_Exhausted_Fails()
    {
        var invitation = InvitationTestData.CreateValid(maxUses: 1);
        invitation.Use();

        var result = invitation.Revoke();

        result.IsFailure.Should().BeTrue("исчерпанное приглашение уже недействительно");
        result.Error!.Code.Should().Be("Invitation.NotValid");
    }

    [Fact]
    public void Revoke_UpdatesTimestamp()
    {
        var invitation = InvitationTestData.CreateValid();
        var before = invitation.UpdatedAt;

        invitation.Revoke();

        invitation.UpdatedAt.Should().BeOnOrAfter(before);
    }
}
