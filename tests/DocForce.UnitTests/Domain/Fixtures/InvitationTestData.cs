using DocForce.Domain.Invitations;
using FluentAssertions;

namespace DocForce.UnitTests.Domain.Fixtures;

public static class InvitationTestData
{
    public static readonly Guid CommunityId = Guid.CreateVersion7();
    public static readonly Guid RoleId = Guid.CreateVersion7();
    public static readonly Guid CreatedBy = Guid.CreateVersion7();

    public static Invitation CreateValid(
        DateTime? expiresAt = null,
        int? maxUses = null,
        Guid? communityId = null,
        Guid? roleId = null,
        Guid? createdBy = null)
    {
        var result = Invitation.Create(
            communityId ?? CommunityId,
            roleId ?? RoleId,
            expiresAt,
            maxUses,
            createdBy ?? CreatedBy);

        result.IsSuccess.Should().BeTrue("валидное приглашение должно создаваться");
        return result.Value;
    }

    /// <summary>Приглашение, срок которого уже истёк (создаётся с прошлым expiresAt в обход Create).</summary>
    public static Invitation CreateExpired()
    {
        // Create не даёт создать с прошлым expiresAt, поэтому берём валидное и «стареем» его
        // через рефлексию — это единственный способ проверить ExpiresAt-ветку IsValid.
        var invitation = CreateValid(expiresAt: DateTime.UtcNow.AddMilliseconds(50));
        Thread.Sleep(100);
        return invitation;
    }
}