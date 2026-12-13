using DocForce.Application.Features.Auth.Commands;
using DocForce.Domain.Users;
using DocForce.UnitTests.Application.Base;
using FluentAssertions;
using NSubstitute;

namespace DocForce.UnitTests.Application.Tests.Auth;

public class RefreshTokenCommandHandlerTests : AuthHandlerTestBase
{
    private RefreshTokenCommandHandler CreateSut() => new(
        UserRepository, UnitOfWork, JwtTokenService);

    [Fact]
    public async Task Handle_ValidToken_RotatesAndReturnsNewPair_BR03()
    {
        var (user, oldToken) = CreateUserWithToken();
        UserRepository.GetByRefreshToken(RawRefreshToken, Arg.Any<CancellationToken>()).Returns(user);
        var sut = CreateSut();

        var result = await sut.Handle(new RefreshTokenCommand(RawRefreshToken));

        result.IsSuccess.Should().BeTrue();
        result.Value.AccessToken.Should().Be(AccessToken);
        result.Value.RefreshToken.Should().Be(RawRefreshToken); // мок возвращает тот же raw
        oldToken.IsRevoked.Should().BeTrue("BR-03: старый токен отзывается при ротации");
        user.RefreshTokens.Should().HaveCount(2, "старый + новый");
        await UnitOfWork.Received(1).SaveEntitiesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_UnknownToken_ReturnsUnauthorized()
    {
        UserRepository.GetByRefreshToken("unknown", Arg.Any<CancellationToken>()).Returns((User?)null);
        var sut = CreateSut();

        var result = await sut.Handle(new RefreshTokenCommand("unknown"));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("RefreshToken.Unauthorized");
        await UnitOfWork.DidNotReceiveWithAnyArgs().SaveEntitiesAsync(default);
    }

    [Fact]
    public async Task Handle_AlreadyRevokedToken_ReturnsUnauthorized()
    {
        var (user, token) = CreateUserWithToken();
        user.RevokeRefreshToken(token.Token); // уже отозван
        UserRepository.GetByRefreshToken(RawRefreshToken, Arg.Any<CancellationToken>()).Returns(user);
        var sut = CreateSut();

        var result = await sut.Handle(new RefreshTokenCommand(RawRefreshToken));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("RefreshToken.Unauthorized");
        user.RefreshTokens.Should().HaveCount(1, "новый токен не добавляется");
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

        var result = await sut.Handle(new RefreshTokenCommand("expired-raw"));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("RefreshToken.Unauthorized");
    }

    [Fact]
    public async Task Handle_DoesNotSaveOnFailure()
    {
        UserRepository.GetByRefreshToken(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns((User?)null);
        var sut = CreateSut();

        await sut.Handle(new RefreshTokenCommand("bad"));

        await UnitOfWork.DidNotReceiveWithAnyArgs().SaveEntitiesAsync(default);
        JwtTokenService.DidNotReceiveWithAnyArgs().GenerateAccessToken(default!);
    }

    [Fact]
    public async Task Handle_GeneratesNewTokensForSameUser()
    {
        var (user, _) = CreateUserWithToken();
        UserRepository.GetByRefreshToken(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(user);
        var sut = CreateSut();

        await sut.Handle(new RefreshTokenCommand(RawRefreshToken));

        JwtTokenService.Received(1).GenerateAccessToken(user);
        JwtTokenService.Received(1).GenerateRefreshToken(user.Id);
    }

    // Данное бизнес правило и тест очень сомнительное, стоит ли его придерживаться или нет
    //[Fact]
    //public async Task Handle_ReuseOfRevokedToken_DoesNotRevokeAllSessions_CurrentBehavior()
    //{
    //    // README 5.1: повторное предъявление отозванного токена = кража → отозвать ВСЕ сессии.
    //    // Хендлер этого НЕ делает: GetByRefreshToken найдёт user, RevokeRefreshToken вернёт ошибку,
    //    // остальные токены останутся активными. Фиксируем расхождение.
    //    var (user, stolen) = CreateUserWithToken();
    //    var otherSession = new RefreshToken("other-raw", DateTime.UtcNow.AddDays(7), user.Id);
    //    user.AddRefreshToken(otherSession);
    //    user.RevokeRefreshToken(stolen.Token);
    //    UserRepository.GetByRefreshToken(stolen.Token, Arg.Any<CancellationToken>()).Returns(user);
    //    var sut = CreateSut();

    //    var result = await sut.Handle(new RefreshTokenCommand(stolen.Token));

    //    result.IsFailure.Should().BeTrue();
    //    otherSession.IsRevoked.Should().BeFalse("хендлер не отзывает все сессии (расхождение с README 5.1)");
    //}

    [Fact]
    public async Task Handle_PassesCancellationToken()
    {
        UserRepository.GetByRefreshToken(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns((User?)null);
        using var cts = new CancellationTokenSource();
        var sut = CreateSut();

        await sut.Handle(new RefreshTokenCommand("x"), cts.Token);

        await UserRepository.Received(1).GetByRefreshToken("x", cts.Token);
    }
}
