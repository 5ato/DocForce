using DocForce.Domain.Invitations;
using DocForce.Share;
using DocForce.UnitTests.Domain.Fixtures;
using FluentAssertions;

namespace DocForce.UnitTests.Domain.Tests.Invitations;

public class InvitationCreateTests
{
    [Fact]
    public void Create_WithValidData_CreatesInvitation()
    {
        var expiresAt = DateTime.UtcNow.AddDays(7);

        var result = Invitation.Create(
            InvitationTestData.CommunityId,
            InvitationTestData.RoleId,
            expiresAt,
            maxUses: 5,
            InvitationTestData.CreatedBy);

        result.IsSuccess.Should().BeTrue();
        var invitation = result.Value;
        invitation.Id.Should().NotBe(Guid.Empty);
        invitation.CommunityId.Should().Be(InvitationTestData.CommunityId);
        invitation.RoleId.Should().Be(InvitationTestData.RoleId);
        invitation.ExpiresAt.Should().Be(expiresAt);
        invitation.MaxUses.Should().Be(5);
        invitation.UsedCount.Should().Be(0);
        invitation.RevokedAt.Should().BeNull();
        invitation.CreatedBy.Should().Be(InvitationTestData.CreatedBy);
        invitation.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(2));
    }

    [Fact]
    public void Create_WithoutExpiresAt_UsesDefaultLifetime()
    {
        var before = DateTime.UtcNow;

        var invitation = InvitationTestData.CreateValid(expiresAt: null, maxUses: null);

        invitation.ExpiresAt.Should().BeCloseTo(
            before.AddDays(Constants.DefaultExpiresInDays),
            TimeSpan.FromSeconds(5),
            "при null expiresAt берётся срок по умолчанию");
    }

    [Fact]
    public void Create_WithNullMaxUses_IsUnlimited()
    {
        var invitation = InvitationTestData.CreateValid(maxUses: null);

        invitation.MaxUses.Should().BeNull();
        invitation.IsValid.Should().BeTrue("безлимитное приглашение действительно, пока не истекло/не отозвано");
    }

    [Fact]
    public void Create_NewInvitation_IsValid()
    {
        var invitation = InvitationTestData.CreateValid();

        invitation.IsValid.Should().BeTrue();
        invitation.RevokedAt.Should().BeNull();
        invitation.UsedCount.Should().Be(0);
    }

    [Fact]
    public void Create_WithExpiresAtInPast_Fails()
    {
        var result = Invitation.Create(
            InvitationTestData.CommunityId,
            InvitationTestData.RoleId,
            DateTime.UtcNow.AddMinutes(-1),
            maxUses: null,
            InvitationTestData.CreatedBy);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Invitation.ExpiresAt");
    }

    [Fact]
    public void Create_WithExpiresAtNow_Fails()
    {
        var now = DateTime.UtcNow;

        var result = Invitation.Create(
            InvitationTestData.CommunityId,
            InvitationTestData.RoleId,
            now,
            maxUses: null,
            InvitationTestData.CreatedBy);

        result.IsFailure.Should().BeTrue("expiresAt обязан быть строго в будущем (BR-43-аналог для приглашений)");
        result.Error!.Code.Should().Be("Invitation.ExpiresAt");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void Create_WithNonPositiveMaxUses_Fails(int maxUses)
    {
        var result = Invitation.Create(
            InvitationTestData.CommunityId,
            InvitationTestData.RoleId,
            DateTime.UtcNow.AddDays(1),
            maxUses,
            InvitationTestData.CreatedBy);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Invitation.MaxUses");
    }

    [Fact]
    public void Create_WithMaxUsesOne_IsAllowed()
    {
        var result = Invitation.Create(
            InvitationTestData.CommunityId,
            InvitationTestData.RoleId,
            DateTime.UtcNow.AddDays(1),
            maxUses: 1,
            InvitationTestData.CreatedBy);

        result.IsSuccess.Should().BeTrue();
        result.Value.MaxUses.Should().Be(1);
    }
}
