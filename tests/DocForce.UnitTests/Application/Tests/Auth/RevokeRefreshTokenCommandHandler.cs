using DocForce.Application.Features.Auth.Commands;
using DocForce.Domain.Users;
using DocForce.UnitTests.Application.Base;
using FluentAssertions;
using NSubstitute;

namespace DocForce.UnitTests.Application.Tests.Auth;

public class RevokeRefreshTokenCommandHandlerTests : AuthHandlerTestBase
{
    private RevokeRefreshTokenCommandHandler CreateSut() => new(UserRepository, UnitOfWork);

    [Fact]
    public async Task Handle_ValidToken_RevokesAndSaves()
    {
        var (user, token) = CreateUserWithToken();
        UserRepository.GetByRefreshToken(RawRefreshToken, Arg.Any<CancellationToken>()).Returns(user);
        var sut = CreateSut();

        var result = await sut.Handle(new RevokeRefreshTokenCommand(RawRefreshToken));

        result.IsSuccess.Should().BeTrue();
        token.IsRevoked.Should().BeTrue();
        await UnitOfWork.Received(1).SaveEntitiesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_UnknownToken_ReturnsUnauthorized_DoesNotSave()
    {
        UserRepository.GetByRefreshToken("unknown", Arg.Any<CancellationToken>()).Returns((User?)null);
        var sut = CreateSut();

        var result = await sut.Handle(new RevokeRefreshTokenCommand("unknown"));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("RefreshToken.Unauthorized");
        await UnitOfWork.DidNotReceiveWithAnyArgs().SaveEntitiesAsync(default);
    }

    [Fact]
    public async Task Handle_AlreadyRevoked_ReturnsUnauthorized_DoesNotSave()
    {
        var (user, token) = CreateUserWithToken();
        user.RevokeRefreshToken(token.Token);
        UserRepository.GetByRefreshToken(RawRefreshToken, Arg.Any<CancellationToken>()).Returns(user);
        var sut = CreateSut();

        var result = await sut.Handle(new RevokeRefreshTokenCommand(RawRefreshToken));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("RefreshToken.Unauthorized");
        await UnitOfWork.DidNotReceiveWithAnyArgs().SaveEntitiesAsync(default);
    }

    [Fact]
    public async Task Handle_ExpiredToken_ReturnsUnauthorized()
    {
        var (user, _) = CreateUserWithToken();
        var expired = new RefreshToken("expired-raw", DateTime.UtcNow.AddMilliseconds(50), user.Id);
        user.AddRefreshToken(expired);
        Thread.Sleep(100);
        UserRepository.GetByRefreshToken("expired-raw", Arg.Any<CancellationToken>()).Returns(user);
        var sut = CreateSut();

        var result = await sut.Handle(new RevokeRefreshTokenCommand("expired-raw"));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("RefreshToken.Unauthorized");
    }

    [Fact]
    public async Task Handle_RevokesOnlyTargetToken()
    {
        var (user, target) = CreateUserWithToken();
        var other = new RefreshToken("other-raw", DateTime.UtcNow.AddDays(7), user.Id);
        user.AddRefreshToken(other);
        UserRepository.GetByRefreshToken(target.Token, Arg.Any<CancellationToken>()).Returns(user);
        var sut = CreateSut();

        await sut.Handle(new RevokeRefreshTokenCommand(target.Token));

        target.IsRevoked.Should().BeTrue();
        other.IsRevoked.Should().BeFalse("logout одной сессии не трогает другие");
    }

    [Fact]
    public async Task Handle_PassesCancellationToken()
    {
        UserRepository.GetByRefreshToken(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns((User?)null);
        using var cts = new CancellationTokenSource();
        var sut = CreateSut();

        await sut.Handle(new RevokeRefreshTokenCommand("x"), cts.Token);

        await UserRepository.Received(1).GetByRefreshToken("x", cts.Token);
    }
}
