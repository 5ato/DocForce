using DocForce.Domain.Communities;
using DocForce.UnitTests.Domain.Fixtures;
using FluentAssertions;

namespace DocForce.UnitTests.Domain.Tests.Communities;

public class CommunityInvariantTests
{
    [Fact]
    public void Invariant_ExactlyOneOwner_ActiveMaintainer()
    {
        var community = CommunityTestData.CreateValidCommunity();

        var owner = community.Members.Single(m => m.UserId == community.OwnerId);
        owner.IsActive.Should().BeTrue();
        community.Roles.Single(r => r.Id == owner.RoleId).Name.Should().Be(Role.Maintainer);
        community.Members.Count(m => m.UserId == community.OwnerId).Should().Be(1);
    }

    [Fact]
    public void Invariant_NoTwoMemberRecordsForSameUserAndCommunity()
    {
        var community = CommunityTestData.CreateValidCommunity();
        var readerId = community.GetRoleId(Role.Reader);    

        community.AddMember(CommunityTestData.OtherUserId, readerId);
        community.LeaveFromCommunity(CommunityTestData.OtherUserId);
        community.AddMember(CommunityTestData.OtherUserId, community.GetRoleId(Role.Contributor));
        community.LeaveFromCommunity(CommunityTestData.OtherUserId);
        community.AddMember(CommunityTestData.OtherUserId, readerId);

        community.Members.Count(m => m.UserId == CommunityTestData.OtherUserId).Should().Be(1);
    }

    [Fact]
    public void Invariant_MemberRoleAlwaysBelongsToCommunity()
    {
        var community = CommunityTestData.CreateValidCommunity();
        community.AddMember(CommunityTestData.OtherUserId, community.GetRoleId(Role.Reader));
        community.AddMember(CommunityTestData.ThirdUserId, community.GetRoleId(Role.Contributor));

        var roleIds = community.Roles.Select(r => r.Id).ToHashSet();

        community.Members.Should().OnlyContain(m => roleIds.Contains(m.RoleId));
    }

    [Fact]
    public void Invariant_AllMembersHaveSameCommunityId()
    {
        var community = CommunityTestData.CreateValidCommunity();
        community.AddMember(CommunityTestData.OtherUserId, community.GetRoleId(Role.Reader));

        community.Members.Should().OnlyContain(m => m.CommunityId == community.Id);
    }

    [Fact]
    public void Invariant_ClosedMember_StaysInCollection()
    {
        var community = CommunityTestData.CreateValidCommunity();
        community.AddMember(CommunityTestData.OtherUserId, community.GetRoleId(Role.Reader));
        community.LeaveFromCommunity(CommunityTestData.OtherUserId);

        community.Members.Should().HaveCount(2, "записи не удаляются, только проставляется LeftAt");
        community.Members.Should().ContainSingle(m => !m.IsActive && m.UserId == CommunityTestData.OtherUserId);
    }
}
