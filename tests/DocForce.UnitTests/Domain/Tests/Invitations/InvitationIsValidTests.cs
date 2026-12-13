using DocForce.UnitTests.Domain.Fixtures;
using FluentAssertions;

namespace DocForce.UnitTests.Domain.Tests.Invitations;

public class InvitationIsValidTests
{
    [Fact]
    public void IsValid_NewUnlimited_True()
    {
        InvitationTestData.CreateValid(maxUses: null).IsValid.Should().BeTrue();
    }

    [Fact]
    public void IsValid_NewLimited_True()
    {
        InvitationTestData.CreateValid(maxUses: 1).IsValid.Should().BeTrue();
    }

    [Fact]
    public void IsValid_Revoked_False()
    {
        var invitation = InvitationTestData.CreateValid();
        invitation.Revoke();
        invitation.IsValid.Should().BeFalse();
    }

    [Fact]
    public void IsValid_Exhausted_False()
    {
        var invitation = InvitationTestData.CreateValid(maxUses: 1);
        invitation.Use();
        invitation.IsValid.Should().BeFalse();
    }

    [Fact]
    public void IsValid_Expired_False()
    {
        InvitationTestData.CreateExpired().IsValid.Should().BeFalse();
    }

    [Fact]
    public void IsValid_AlmostExpired_True()
    {
        var invitation = InvitationTestData.CreateValid(expiresAt: DateTime.UtcNow.AddMinutes(5));
        invitation.IsValid.Should().BeTrue();
    }
}
