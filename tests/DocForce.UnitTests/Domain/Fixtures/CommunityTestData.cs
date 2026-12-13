using DocForce.Domain.Communities;
using FluentAssertions;

namespace DocForce.UnitTests.Domain.Fixtures;

public static class CommunityTestData
{
    public static readonly Guid OwnerId = Guid.CreateVersion7();
    public static readonly Guid OtherUserId = Guid.CreateVersion7();
    public static readonly Guid ThirdUserId = Guid.CreateVersion7();

    public static Community CreateValidCommunity(Guid? ownerId = null)
    {
        var result = Community.Create("Test Community", ownerId ?? OwnerId);
        result.IsSuccess.Should().BeTrue("валидное сообщество должно создаваться");
        return result.Value;
    }

    public static Guid GetRoleId(this Community community, string name)
        => community.Roles.Single(r => r.Name.Equals(name, StringComparison.OrdinalIgnoreCase)).Id;

    public static Guid GetMemberId(this Community community, Guid userId)
        => community.Members.Single(m => m.UserId == userId).Id;
}
