using DocForce.UnitTests.Domain.Fixtures;
using FluentAssertions;

namespace DocForce.UnitTests.Domain.Tests.Invitations;

public class InvitationInvariantTests
{
    [Fact]
    public void Invariant_NewInvitation_HasZeroUsedCount()
    {
        InvitationTestData.CreateValid().UsedCount.Should().Be(0);
    }

    [Fact]
    public void Invariant_UsedCountNeverExceedsMaxUses()
    {
        var invitation = InvitationTestData.CreateValid(maxUses: 3);

        for (var i = 0; i < 10; i++)
            invitation.Use(); // лишние вызовы должны падать

        invitation.UsedCount.Should().Be(3);
        invitation.UsedCount.Should().BeLessThanOrEqualTo(invitation.MaxUses!.Value);
    }

    [Fact]
    public void Invariant_RevokedInvitation_NeverValid()
    {
        var invitation = InvitationTestData.CreateValid(maxUses: null);
        invitation.Revoke();

        // сколько бы раз ни пытались использовать — валидность не вернётся
        invitation.Use().IsFailure.Should().BeTrue();
        invitation.IsValid.Should().BeFalse();
    }

    [Fact]
    public void Invariant_RevokeIsTerminal()
    {
        var invitation = InvitationTestData.CreateValid();
        invitation.Revoke();
        var revokedAt = invitation.RevokedAt;

        invitation.Revoke().IsFailure.Should().BeTrue();
        invitation.RevokedAt.Should().Be(revokedAt, "повторный Revoke не меняет время отзыва");
    }

    [Fact]
    public void Invariant_InvitationBelongsToCommunityAndRole()
    {
        var invitation = InvitationTestData.CreateValid();

        invitation.CommunityId.Should().Be(InvitationTestData.CommunityId);
        invitation.RoleId.Should().Be(InvitationTestData.RoleId);
        invitation.CreatedBy.Should().Be(InvitationTestData.CreatedBy);
    }
}
