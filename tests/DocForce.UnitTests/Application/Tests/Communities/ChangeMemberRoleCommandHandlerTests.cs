using DocForce.Application.Features.Community.Commands;
using DocForce.Domain.Communities;
using DocForce.UnitTests.Application.Base;
using FluentAssertions;
using NSubstitute;

namespace DocForce.UnitTests.Application.Tests.Communities;

public class ChangeMemberRoleCommandHandlerTests : CommunityHandlerTestBase
{
    private ChangeMemberRoleCommandHandler CreateSut() => new(CommunityRepository, UnitOfWork);

    [Fact]
    public async Task Handle_ValidRole_ChangesAndSaves()
    {
        var community = CreateCommunityWithMembers().community;
        var memberId = MemberIdOf(community, OtherUserId);
        var maintainerRoleId = RoleIdOf(community, Role.Maintainer);
        CommunityRepository.GetById(community.Id, Arg.Any<CancellationToken>()).Returns(community);
        var sut = CreateSut();

        var result = await sut.Handle(new ChangeMemberRoleCommand(community.Id, memberId, maintainerRoleId));

        result.IsSuccess.Should().BeTrue();
        community.Members.Single(m => m.Id == memberId).RoleId.Should().Be(maintainerRoleId);
        await UnitOfWork.Received(1).SaveEntitiesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_UnknownCommunity_ReturnsNotFound()
    {
        CommunityRepository.GetById(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns((Community?)null);
        var sut = CreateSut();

        var result = await sut.Handle(new ChangeMemberRoleCommand(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7()));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Community.NotFound");
        await UnitOfWork.DidNotReceiveWithAnyArgs().SaveEntitiesAsync(default);
    }

    [Fact]
    public async Task Handle_RoleNotInCommunity_ReturnsNotFound_BR16()
    {
        var community = CreateCommunityWithMembers().community;
        var memberId = MemberIdOf(community, OtherUserId);
        CommunityRepository.GetById(community.Id, Arg.Any<CancellationToken>()).Returns(community);
        var sut = CreateSut();

        var result = await sut.Handle(
            new ChangeMemberRoleCommand(community.Id, memberId, Guid.CreateVersion7()));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Role.NotFound");
        await UnitOfWork.DidNotReceiveWithAnyArgs().SaveEntitiesAsync(default);
    }

    [Fact]
    public async Task Handle_UnknownMember_ReturnsNotFound()
    {
        var community = CreateCommunityWithMembers().community;
        var readerRoleId = RoleIdOf(community, Role.Reader);
        CommunityRepository.GetById(community.Id, Arg.Any<CancellationToken>()).Returns(community);
        var sut = CreateSut();

        var result = await sut.Handle(
            new ChangeMemberRoleCommand(community.Id, Guid.CreateVersion7(), readerRoleId));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Member.NotFound");
    }

    [Fact]
    public async Task Handle_ChangeOwnerRole_CurrentlySucceeds_BR12Violation()
    {
        var community = CreateCommunityWithMembers().community;
        var ownerMemberId = MemberIdOf(community, OwnerId);
        var readerRoleId = RoleIdOf(community, Role.Reader);
        var maintainerRoleId = RoleIdOf(community, Role.Maintainer);
        CommunityRepository.GetById(community.Id, Arg.Any<CancellationToken>()).Returns(community);
        var sut = CreateSut();

        var result = await sut.Handle(new ChangeMemberRoleCommand(community.Id, ownerMemberId, readerRoleId));

        result.IsFailure.Should().BeTrue("BR-12 не защищён (расхождение)");
        community.Members.Single(m => m.UserId == OwnerId).RoleId.Should().Be(maintainerRoleId);
    }

    [Fact]
    public async Task Handle_ChangeRoleOfExcludedMember_ReturnsNotActive()
    {
        var community = CreateCommunityWithMembers().community;
        var memberId = MemberIdOf(community, OtherUserId);
        community.ExcludeMember(memberId);
        var readerRoleId = RoleIdOf(community, Role.Reader);
        CommunityRepository.GetById(community.Id, Arg.Any<CancellationToken>()).Returns(community);
        var sut = CreateSut();

        var result = await sut.Handle(new ChangeMemberRoleCommand(community.Id, memberId, readerRoleId));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Member.NotActive");
        await UnitOfWork.DidNotReceiveWithAnyArgs().SaveEntitiesAsync(default);
    }

    [Fact]
    public async Task Handle_SameRole_NoOpSaves()
    {
        var community = CreateCommunityWithMembers().community;
        var memberId = MemberIdOf(community, OtherUserId);
        var contributorRoleId = RoleIdOf(community, Role.Contributor);
        CommunityRepository.GetById(community.Id, Arg.Any<CancellationToken>()).Returns(community);
        var sut = CreateSut();

        var result = await sut.Handle(new ChangeMemberRoleCommand(community.Id, memberId, contributorRoleId));

        result.IsSuccess.Should().BeTrue();
        community.Members.Single(m => m.Id == memberId).RoleId.Should().Be(contributorRoleId);
        await UnitOfWork.Received(1).SaveEntitiesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_DoesNotCheckCallerPermissions()
    {
        // README 9.6: смена роли требует MemberManage. Хендлер не принимает callerId вообще —
        // авторизация должна быть в контроллере/pipeline. Фиксируем архитектурное решение.
        var community = CreateCommunityWithMembers().community;
        var memberId = MemberIdOf(community, OtherUserId);
        var maintainerRoleId = RoleIdOf(community, Role.Maintainer);
        CommunityRepository.GetById(community.Id, Arg.Any<CancellationToken>()).Returns(community);
        var sut = CreateSut();

        var result = await sut.Handle(new ChangeMemberRoleCommand(community.Id, memberId, maintainerRoleId));

        result.IsSuccess.Should().BeTrue("хендлер не знает про caller (авторизация в контроллере)");
    }

    [Fact]
    public async Task Handle_PassesCancellationToken()
    {
        var community = CreateCommunityWithMembers().community;
        var memberId = MemberIdOf(community, OtherUserId);
        var readerRoleId = RoleIdOf(community, Role.Reader);
        CommunityRepository.GetById(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(community);
        using var cts = new CancellationTokenSource();
        var sut = CreateSut();

        await sut.Handle(new ChangeMemberRoleCommand(community.Id, memberId, readerRoleId), cts.Token);

        await CommunityRepository.Received(1).GetById(community.Id, cts.Token);
        await UnitOfWork.Received(1).SaveEntitiesAsync(cts.Token);
    }
}
