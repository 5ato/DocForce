using DocForce.Domain.Communities;
using DocForce.Share;
using DocForce.UnitTests.Domain.Fixtures;
using FluentAssertions;

namespace DocForce.UnitTests.Domain.Tests.Communities;

public class CommunityAddMemberTests
{
    [Fact]
    public void AddMember_NewUser_CreatesActiveMember_BR13()
    {
        var community = CommunityTestData.CreateValidCommunity();
        var roleId = community.GetRoleId(Role.Contributor);

        var result = community.AddMember(CommunityTestData.OtherUserId, roleId);

        result.IsSuccess.Should().BeTrue();
        var member = community.Members.Single(m => m.UserId == CommunityTestData.OtherUserId);
        member.IsActive.Should().BeTrue();
        member.RoleId.Should().Be(roleId);
        member.CommunityId.Should().Be(community.Id);
    }

    [Fact]
    public void AddMember_WithRoleFromAnotherCommunity_Fails_BR16()
    {
        var community = CommunityTestData.CreateValidCommunity();
        var foreignRoleId = Guid.CreateVersion7();

        var result = community.AddMember(CommunityTestData.OtherUserId, foreignRoleId);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Role.NotFound");
        community.Members.Should().HaveCount(1, "новый участник не должен добавляться");
    }

    [Fact]
    public void AddMember_AlreadyActiveMember_Fails_BR13()
    {
        var community = CommunityTestData.CreateValidCommunity();
        var roleId = community.GetRoleId(Role.Contributor);
        community.AddMember(CommunityTestData.OtherUserId, roleId);

        var result = community.AddMember(CommunityTestData.OtherUserId, roleId);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Community.Members.Already");
        community.Members.Should().HaveCount(2);
    }

    [Fact]
    public void AddMember_AfterLeave_ReusesSameRecord_BR14()
    {
        var community = CommunityTestData.CreateValidCommunity();
        var contributorId = community.GetRoleId(Role.Contributor);
        var readerId = community.GetRoleId(Role.Reader);

        var addResult = community.AddMember(CommunityTestData.OtherUserId, contributorId);
        var originalMemberId = addResult.Value.Id;
        community.LeaveFromCommunity(CommunityTestData.OtherUserId);

        var rejoinResult = community.AddMember(CommunityTestData.OtherUserId, readerId);

        rejoinResult.IsSuccess.Should().BeTrue();
        rejoinResult.Value.Id.Should().Be(originalMemberId, "BR-14: запись участника не пересоздаётся");
        rejoinResult.Value.IsActive.Should().BeTrue();
        rejoinResult.Value.LeftAt.Should().BeNull();
        rejoinResult.Value.RoleId.Should().Be(readerId, "роль берётся из приглашения");
        community.Members.Should().HaveCount(2);
    }

    [Fact]
    public void AddMember_WithInactiveRole_ReactivatesAndSetsNewRole_BR14()
    {
        var community = CommunityTestData.CreateValidCommunity();
        var contributorId = community.GetRoleId(Role.Contributor);
        var maintainerId = community.GetRoleId(Role.Maintainer);
        community.AddMember(CommunityTestData.OtherUserId, contributorId);
        community.ExcludeMember(community.GetMemberId(CommunityTestData.OtherUserId));

        var result = community.AddMember(CommunityTestData.OtherUserId, maintainerId);

        result.IsSuccess.Should().BeTrue();
        result.Value.RoleId.Should().Be(maintainerId);
        result.Value.IsActive.Should().BeTrue();
    }

    [Fact]
    public void AddMember_WhenActiveMembersReachLimit_Fails_BR15()
    {
        var community = CommunityTestData.CreateValidCommunity();
        var readerId = community.GetRoleId(Role.Reader);

        // уже есть 1 активный (owner); добираем до лимита
        for (var i = 1; i < Constants.CommunityMaxMembers; i++)
        {
            var userId = Guid.CreateVersion7();
            community.AddMember(userId, readerId).IsSuccess.Should().BeTrue();
        }

        community.Members.Count(m => m.IsActive).Should().Be(Constants.CommunityMaxMembers);

        var overflow = community.AddMember(Guid.CreateVersion7(), readerId);

        overflow.IsFailure.Should().BeTrue();
        overflow.Error!.Code.Should().Be("Community.Members.Overflow");
    }

    [Fact]
    public void AddMember_WhenLeftMembersExist_LimitCountsOnlyActive_BR15()
    {
        var community = CommunityTestData.CreateValidCommunity();
        var readerId = community.GetRoleId(Role.Reader);

        for (var i = 1; i < Constants.CommunityMaxMembers; i++)
            community.AddMember(Guid.CreateVersion7(), readerId);

        // освобождаем одно место выходом
        var leaveUserId = community.Members.First(m => m.UserId != CommunityTestData.OwnerId).UserId;
        community.LeaveFromCommunity(leaveUserId).IsSuccess.Should().BeTrue();

        var result = community.AddMember(Guid.CreateVersion7(), readerId);

        result.IsSuccess.Should().BeTrue("лимит считается только по активным участникам");
    }

    [Fact]
    public void AddMember_IncreasesUpdatedAt()
    {
        var community = CommunityTestData.CreateValidCommunity();
        var before = community.UpdatedAt;

        community.AddMember(CommunityTestData.OtherUserId, community.GetRoleId(Role.Reader));

        community.UpdatedAt.Should().BeOnOrAfter(before);
    }
}
