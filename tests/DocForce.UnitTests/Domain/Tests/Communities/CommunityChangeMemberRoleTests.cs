using DocForce.Domain.Communities;
using DocForce.UnitTests.Domain.Fixtures;
using FluentAssertions;

namespace DocForce.UnitTests.Domain.Tests.Communities;

public class CommunityChangeMemberRoleTests
{
    [Fact]
    public void ChangeMemberRole_ValidRole_UpdatesRole()
    {
        var community = CommunityTestData.CreateValidCommunity();
        community.AddMember(CommunityTestData.OtherUserId, community.GetRoleId(Role.Reader));
        var memberId = community.GetMemberId(CommunityTestData.OtherUserId);
        var contributorId = community.GetRoleId(Role.Contributor);

        var result = community.ChangeMemberRole(contributorId, memberId);

        result.IsSuccess.Should().BeTrue();
        community.Members.Single(m => m.Id == memberId).RoleId.Should().Be(contributorId);
    }

    [Fact]
    public void ChangeMemberRole_ToUnknownRole_Fails_BR16()
    {
        var community = CommunityTestData.CreateValidCommunity();
        community.AddMember(CommunityTestData.OtherUserId, community.GetRoleId(Role.Reader));
        var memberId = community.GetMemberId(CommunityTestData.OtherUserId);

        var result = community.ChangeMemberRole(Guid.CreateVersion7(), memberId);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Role.NotFound");
    }

    [Fact]
    public void ChangeMemberRole_UnknownMember_Fails()
    {
        var community = CommunityTestData.CreateValidCommunity();

        var result = community.ChangeMemberRole(community.GetRoleId(Role.Reader), Guid.CreateVersion7());

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Member.NotFound");
    }

    [Fact]
    public void ChangeMemberRole_ForOwner_Fails_BR12()
    {
        var community = CommunityTestData.CreateValidCommunity();
        var ownerMemberId = community.GetMemberId(CommunityTestData.OwnerId);
        var readerId = community.GetRoleId(Role.Reader);

        var result = community.ChangeMemberRole(readerId, ownerMemberId);

        result.IsFailure.Should().BeTrue("BR-12: роль владельца неизменяема");
        result.Error!.Code.Should().Be("Community.Owner.ChangeRole");
        community.Members.Single(m => m.UserId == CommunityTestData.OwnerId).RoleId
            .Should().Be(community.GetRoleId(Role.Maintainer));
    }

    [Fact]
    public void ChangeMemberRole_ForInactiveMember_Fails()
    {
        var community = CommunityTestData.CreateValidCommunity();
        community.AddMember(CommunityTestData.OtherUserId, community.GetRoleId(Role.Reader));
        var memberId = community.GetMemberId(CommunityTestData.OtherUserId);
        community.LeaveFromCommunity(CommunityTestData.OtherUserId);

        var result = community.ChangeMemberRole(community.GetRoleId(Role.Contributor), memberId);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Member.NotActive");
    }
}
