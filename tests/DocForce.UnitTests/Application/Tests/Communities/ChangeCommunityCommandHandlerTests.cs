using DocForce.Application.Features.Community.Commands;
using DocForce.Domain.Communities;
using DocForce.Share;
using DocForce.UnitTests.Application.Base;
using FluentAssertions;
using NSubstitute;

namespace DocForce.UnitTests.Application.Tests.Communities;

public class ChangeCommunityCommandHandlerTests : CommunityHandlerTestBase
{
    private ChangeCommunityCommandHandler CreateSut() => new(CommunityRepository, UnitOfWork);

    [Fact]
    public async Task Handle_ValidName_ChangesAndSaves()
    {
        var community = CreateCommunityWithMembers().community;
        CommunityRepository.GetById(community.Id, Arg.Any<CancellationToken>()).Returns(community);
        var sut = CreateSut();

        var result = await sut.Handle(new ChangeCommunityCommand(community.Id, "New Name"));

        result.IsSuccess.Should().BeTrue();
        community.Name.Should().Be("New Name");
        await UnitOfWork.Received(1).SaveEntitiesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_NullName_NoOpSuccess()
    {
        var community = CreateCommunityWithMembers().community;
        var originalName = community.Name;
        CommunityRepository.GetById(community.Id, Arg.Any<CancellationToken>()).Returns(community);
        var sut = CreateSut();

        var result = await sut.Handle(new ChangeCommunityCommand(community.Id, null));

        result.IsSuccess.Should().BeTrue();
        community.Name.Should().Be(originalName, "null = «не менять»");
        await UnitOfWork.Received(1).SaveEntitiesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_UnknownCommunity_ReturnsNotFound()
    {
        CommunityRepository.GetById(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns((Community?)null);
        var sut = CreateSut();

        var result = await sut.Handle(new ChangeCommunityCommand(Guid.CreateVersion7(), "Name"));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Community.NotFound");
        await UnitOfWork.DidNotReceiveWithAnyArgs().SaveEntitiesAsync(default);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Handle_EmptyName_ReturnsDomainError(string name)
    {
        var community = CreateCommunityWithMembers().community;
        CommunityRepository.GetById(community.Id, Arg.Any<CancellationToken>()).Returns(community);
        var sut = CreateSut();

        var result = await sut.Handle(new ChangeCommunityCommand(community.Id, name));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Community.Name.Required");
        community.Name.Should().Be("Team", "имя не меняется при ошибке");
        await UnitOfWork.DidNotReceiveWithAnyArgs().SaveEntitiesAsync(default);
    }

    [Fact]
    public async Task Handle_TooShortName_ReturnsDomainError()
    {
        var community = CreateCommunityWithMembers().community;
        CommunityRepository.GetById(community.Id, Arg.Any<CancellationToken>()).Returns(community);
        var sut = CreateSut();

        var result = await sut.Handle(
            new ChangeCommunityCommand(community.Id, new string('a', Constants.CommunityNameMinLength - 1)));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Community.Name.ToShort");
        await UnitOfWork.DidNotReceiveWithAnyArgs().SaveEntitiesAsync(default);
    }

    [Fact]
    public async Task Handle_TooLongName_ReturnsDomainError()
    {
        var community = CreateCommunityWithMembers().community;
        CommunityRepository.GetById(community.Id, Arg.Any<CancellationToken>()).Returns(community);
        var sut = CreateSut();

        var result = await sut.Handle(
            new ChangeCommunityCommand(community.Id, new string('a', Constants.CommunityNameMaxLength + 1)));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Community.Name.TooLong");
        await UnitOfWork.DidNotReceiveWithAnyArgs().SaveEntitiesAsync(default);
    }

    [Fact]
    public async Task Handle_PassesCancellationTokenToRepository()
    {
        var community = CreateCommunityWithMembers().community;
        CommunityRepository.GetById(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(community);
        using var cts = new CancellationTokenSource();
        var sut = CreateSut();

        await sut.Handle(new ChangeCommunityCommand(community.Id, "NewNEW"), cts.Token);

        await CommunityRepository.Received(1).GetById(community.Id, cts.Token);
        await UnitOfWork.Received(1).SaveEntitiesAsync(cts.Token);
    }
}