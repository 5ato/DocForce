using DocForce.Application.Features.Community.Commands;
using DocForce.Domain.Communities;
using DocForce.UnitTests.Application.Base;
using FluentAssertions;
using NSubstitute;

namespace DocForce.UnitTests.Application.Tests.Communities;

public class DeleteCommunityCommandHandlerTests : CommunityHandlerTestBase
{
    private DeleteCommunityCommandHandler CreateSut() => new(
        UserRepository, CommunityRepository, UnitOfWork);

    [Fact]
    public async Task Handle_OwnerDeletes_RemovesAndSaves()
    {
        var community = CreateCommunityWithMembers().community;
        CommunityRepository.GetById(community.Id, Arg.Any<CancellationToken>()).Returns(community);
        var sut = CreateSut();

        var result = await sut.Handle(new DeleteCommunityCommand(community.Id, OwnerId));

        result.IsSuccess.Should().BeTrue();
        await CommunityRepository.Received(1).DeleteAsync(community, Arg.Any<CancellationToken>());
        await UnitOfWork.Received(1).SaveEntitiesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_UnknownUser_ReturnsUserNotFound()
    {
        UserRepository.UserExistById(OwnerId, Arg.Any<CancellationToken>()).Returns(false);
        var sut = CreateSut();

        var result = await sut.Handle(new DeleteCommunityCommand(Guid.CreateVersion7(), OwnerId));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("User.NotFound");
        await CommunityRepository.DidNotReceiveWithAnyArgs().GetById(default, default);
    }

    [Fact]
    public async Task Handle_UnknownCommunity_ReturnsNotFound()
    {
        CommunityRepository.GetById(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns((Community?)null);
        var sut = CreateSut();

        var result = await sut.Handle(new DeleteCommunityCommand(Guid.CreateVersion7(), OwnerId));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Community.NotFound");
        await CommunityRepository.DidNotReceiveWithAnyArgs().DeleteAsync(default!, default);
    }

    [Fact]
    public async Task Handle_NonOwnerDeletes_CurrentlyAllowed_NoOwnershipCheck()
    {
        var community = CreateCommunityWithMembers().community;
        CommunityRepository.GetById(community.Id, Arg.Any<CancellationToken>()).Returns(community);
        var sut = CreateSut();

        var result = await sut.Handle(new DeleteCommunityCommand(community.Id, OtherUserId));

        result.IsFailure.Should().BeTrue();
        await CommunityRepository.DidNotReceiveWithAnyArgs().DeleteAsync(default!, default);
    }

    [Fact]
    public async Task Handle_DoesNotSaveOnUserNotFound()
    {
        UserRepository.UserExistById(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(false);
        var sut = CreateSut();

        await sut.Handle(new DeleteCommunityCommand(Guid.CreateVersion7(), OwnerId));

        await UnitOfWork.DidNotReceiveWithAnyArgs().SaveEntitiesAsync(default);
    }

    [Fact]
    public async Task Handle_PassesCancellationToken()
    {
        var community = CreateCommunityWithMembers().community;
        CommunityRepository.GetById(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(community);
        using var cts = new CancellationTokenSource();
        var sut = CreateSut();

        await sut.Handle(new DeleteCommunityCommand(community.Id, OwnerId), cts.Token);

        await UserRepository.Received(1).UserExistById(OwnerId, cts.Token);
        await CommunityRepository.Received(1).GetById(community.Id, cts.Token);
        await CommunityRepository.Received(1).DeleteAsync(community, cts.Token);
    }
}
