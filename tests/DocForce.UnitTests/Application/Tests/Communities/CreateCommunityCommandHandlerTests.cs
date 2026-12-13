using DocForce.Application.Features.Community.Commands;
using DocForce.Domain.Communities;
using DocForce.Share;
using DocForce.UnitTests.Application.Base;
using FluentAssertions;
using NSubstitute;

namespace DocForce.UnitTests.Application.Tests.Communities;

public class CreateCommunityCommandHandlerTests : CommunityHandlerTestBase
{
    private CreateCommunityCommandHandler CreateSut() => new(
        CommunityRepository, UserRepository, UnitOfWork);

    [Fact]
    public async Task Handle_ValidOwner_CreatesAndSaves_BR10()
    {
        CommunityRepository.GetCountCommunityPerUser(OwnerId, Arg.Any<CancellationToken>()).Returns(0);
        var sut = CreateSut();

        var result = await sut.Handle(new CreateCommunityCommand("My Team", OwnerId));

        result.IsSuccess.Should().BeTrue();
        await CommunityRepository.Received(1).AddAsync(
            Arg.Is<Community>(c =>
                c.Name == "My Team" &&
                c.OwnerId == OwnerId &&
                c.Members.Count(m => m.IsActive) == 1 &&
                c.Roles.Count == 3),
            Arg.Any<CancellationToken>());
        await UnitOfWork.Received(1).SaveEntitiesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_UnknownOwner_ReturnsUserNotFound()
    {
        UserRepository.UserExistById(OwnerId, Arg.Any<CancellationToken>()).Returns(false);
        var sut = CreateSut();

        var result = await sut.Handle(new CreateCommunityCommand("Team", OwnerId));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("User.NotFound");
        await CommunityRepository.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
        await UnitOfWork.DidNotReceiveWithAnyArgs().SaveEntitiesAsync(default);
    }

    [Fact]
    public async Task Handle_WhenLimitReached_ReturnsOverflow_BR15()
    {
        CommunityRepository.GetCountCommunityPerUser(OwnerId, Arg.Any<CancellationToken>())
            .Returns(Constants.MaxCommunitiesPerUser);
        var sut = CreateSut();

        var result = await sut.Handle(new CreateCommunityCommand("Team", OwnerId));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Community.Overflow");
        await CommunityRepository.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }

    [Fact]
    public async Task Handle_WhenBelowLimit_Allows()
    {
        CommunityRepository.GetCountCommunityPerUser(OwnerId, Arg.Any<CancellationToken>())
            .Returns(Constants.MaxCommunitiesPerUser - 1);
        var sut = CreateSut();

        var result = await sut.Handle(new CreateCommunityCommand("Team", OwnerId));

        result.IsSuccess.Should().BeTrue();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Handle_EmptyName_ReturnsDomainError(string? name)
    {
        CommunityRepository.GetCountCommunityPerUser(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(0);
        var sut = CreateSut();

        var result = await sut.Handle(new CreateCommunityCommand(name!, OwnerId));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Community.Name.Required");
        await UnitOfWork.DidNotReceiveWithAnyArgs().SaveEntitiesAsync(default);
    }

    [Fact]
    public async Task Handle_TooShortName_ReturnsDomainError()
    {
        CommunityRepository.GetCountCommunityPerUser(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(0);
        var sut = CreateSut();

        var result = await sut.Handle(new CreateCommunityCommand("a", OwnerId));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Community.Name.ToShort");
    }

    [Fact]
    public async Task Handle_TooLongName_ReturnsDomainError()
    {
        CommunityRepository.GetCountCommunityPerUser(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(0);
        var sut = CreateSut();

        var result = await sut.Handle(
            new CreateCommunityCommand(new string('a', Constants.CommunityNameMaxLength + 1), OwnerId));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Community.Name.TooLong");
    }

    [Fact]
    public async Task Handle_CreatedCommunity_OwnerIsActiveMaintainer_BR10()
    {
        CommunityRepository.GetCountCommunityPerUser(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(0);
        Community? captured = null;
        CommunityRepository.AddAsync(Arg.Do<Community>(c => captured = c), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
        var sut = CreateSut();

        await sut.Handle(new CreateCommunityCommand("Team", OwnerId));

        captured.Should().NotBeNull();
        var ownerMember = captured!.Members.Single(m => m.UserId == OwnerId);
        ownerMember.IsActive.Should().BeTrue();
        captured.Roles.Single(r => r.Id == ownerMember.RoleId).Name.Should().Be(Role.Maintainer);
    }

    [Fact]
    public async Task Handle_CreatedCommunity_HasThreeSystemRoles_BR11()
    {
        CommunityRepository.GetCountCommunityPerUser(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(0);
        Community? captured = null;
        CommunityRepository.AddAsync(Arg.Do<Community>(c => captured = c), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
        var sut = CreateSut();

        await sut.Handle(new CreateCommunityCommand("Team", OwnerId));

        captured!.Roles.Select(r => r.Name)
            .Should().BeEquivalentTo(Role.Reader, Role.Contributor, Role.Maintainer);
    }

    [Fact]
    public async Task Handle_PassesCancellationToken()
    {
        CommunityRepository.GetCountCommunityPerUser(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(0);
        using var cts = new CancellationTokenSource();
        var sut = CreateSut();

        await sut.Handle(new CreateCommunityCommand("Team", OwnerId), cts.Token);

        await UserRepository.Received(1).UserExistById(OwnerId, cts.Token);
        await CommunityRepository.Received(1).GetCountCommunityPerUser(OwnerId, cts.Token);
        await UnitOfWork.Received(1).SaveEntitiesAsync(cts.Token);
    }

    [Fact]
    public async Task Handle_OnNameError_DoesNotCheckLimitOrSave()
    {
        var sut = CreateSut();

        await sut.Handle(new CreateCommunityCommand("", OwnerId));

        await CommunityRepository.DidNotReceiveWithAnyArgs().GetCountCommunityPerUser(default, default);
        await UnitOfWork.DidNotReceiveWithAnyArgs().SaveEntitiesAsync(default);
    }
}
