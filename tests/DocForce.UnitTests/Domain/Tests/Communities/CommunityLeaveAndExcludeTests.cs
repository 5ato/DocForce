using DocForce.Domain.Communities;
using DocForce.UnitTests.Domain.Fixtures;
using FluentAssertions;

namespace DocForce.UnitTests.Domain.Tests.Communities;

public class CommunityLeaveAndExcludeTests
{
    [Fact]
    public void LeaveFromCommunity_RegularMember_SetsLeftAt()
    {
        var community = CommunityTestData.CreateValidCommunity();
        community.AddMember(CommunityTestData.OtherUserId, community.GetRoleId(Role.Contributor));

        var result = community.LeaveFromCommunity(CommunityTestData.OtherUserId);

        result.IsSuccess.Should().BeTrue();
        var member = community.Members.Single(m => m.UserId == CommunityTestData.OtherUserId);
        member.IsActive.Should().BeFalse();
        member.LeftAt.Should().NotBeNull();
    }

    [Fact]
    public void LeaveFromCommunity_Owner_Fails_BR12()
    {
        var community = CommunityTestData.CreateValidCommunity();

        var result = community.LeaveFromCommunity(CommunityTestData.OwnerId);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Member.Owner.Leave");
        community.Members.Single(m => m.UserId == CommunityTestData.OwnerId).IsActive.Should().BeTrue();
    }

    [Fact]
    public void LeaveFromCommunity_NotAMember_Fails()
    {
        var community = CommunityTestData.CreateValidCommunity();

        var result = community.LeaveFromCommunity(CommunityTestData.ThirdUserId);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Member.NotFound");
    }

    [Fact]
    public void LeaveFromCommunity_AlreadyLeft_Fails()
    {
        var community = CommunityTestData.CreateValidCommunity();
        community.AddMember(CommunityTestData.OtherUserId, community.GetRoleId(Role.Reader));
        community.LeaveFromCommunity(CommunityTestData.OtherUserId);

        var result = community.LeaveFromCommunity(CommunityTestData.OtherUserId);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Member.NotActive");
    }

    [Fact]
    public void ExcludeMember_RegularMember_SetsLeftAt()
    {
        var community = CommunityTestData.CreateValidCommunity();
        community.AddMember(CommunityTestData.OtherUserId, community.GetRoleId(Role.Reader));
        var memberId = community.GetMemberId(CommunityTestData.OtherUserId);

        var result = community.ExcludeMember(memberId);

        result.IsSuccess.Should().BeTrue();
        community.Members.Single(m => m.Id == memberId).IsActive.Should().BeFalse();
    }

    [Fact]
    public void ExcludeMember_Owner_Fails_BR12()
    {
        var community = CommunityTestData.CreateValidCommunity();
        var ownerMemberId = community.GetMemberId(CommunityTestData.OwnerId);

        var result = community.ExcludeMember(ownerMemberId);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Member.Owner.Exclude");
        community.Members.Single(m => m.UserId == CommunityTestData.OwnerId).IsActive.Should().BeTrue();
    }

    [Fact]
    public void ExcludeMember_UnknownMember_Fails()
    {
        var community = CommunityTestData.CreateValidCommunity();

        var result = community.ExcludeMember(Guid.CreateVersion7());

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Member.NotFound");
    }

    [Fact]
    public void ExcludeMember_AlreadyLeft_Fails()
    {
        var community = CommunityTestData.CreateValidCommunity();
        community.AddMember(CommunityTestData.OtherUserId, community.GetRoleId(Role.Reader));
        var memberId = community.GetMemberId(CommunityTestData.OtherUserId);
        community.ExcludeMember(memberId);

        var result = community.ExcludeMember(memberId);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Member.NotActive");
    }
}
