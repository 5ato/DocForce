using DocForce.Application.Features.Auth.Commands;
using DocForce.Domain.Users;
using DocForce.UnitTests.Application.Base;
using FluentAssertions;
using NSubstitute;

namespace DocForce.UnitTests.Application.Tests.Auth;

public class LoginUserCommandHandlerTests : AuthHandlerTestBase
{
    private LoginUserCommandHandler CreateSut() => new(
        UserRepository, UnitOfWork, JwtTokenService, PasswordHasher);

    [Fact]
    public async Task Handle_ValidCredentials_ReturnsTokensAndAddsRefreshToken()
    {
        var (user, _) = CreateUserWithToken();
        user.RevokeRefreshToken(user.RefreshTokens.Single().Token); // изолируем: старый токен не мешает
        UserRepository.GetByUsername("alice", Arg.Any<CancellationToken>()).Returns(user);
        PasswordHasher.VerifyPassword("pwd", user.PasswordHash).Returns(true);
        var sut = CreateSut();

        var result = await sut.Handle(new LoginUserCommand("alice", "pwd"));

        result.IsSuccess.Should().BeTrue();
        result.Value.AccessToken.Should().Be(AccessToken);
        result.Value.RefreshToken.Should().Be(RawRefreshToken);
        user.RefreshTokens.Should().HaveCount(2, "старый + новый");
        await UnitOfWork.Received(1).SaveEntitiesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_UnknownUser_ReturnsNotFound()
    {
        UserRepository.GetByUsername("ghost", Arg.Any<CancellationToken>()).Returns((User?)null);
        var sut = CreateSut();

        var result = await sut.Handle(new LoginUserCommand("ghost", "pwd"));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("User.NotFound");
        await UnitOfWork.DidNotReceiveWithAnyArgs().SaveEntitiesAsync(default);
    }

    [Fact]
    public async Task Handle_WrongPassword_ReturnsBadRequest()
    {
        var (user, _) = CreateUserWithToken();
        UserRepository.GetByUsername("alice", Arg.Any<CancellationToken>()).Returns(user);
        PasswordHasher.VerifyPassword("wrong", user.PasswordHash).Returns(false);
        var sut = CreateSut();

        var result = await sut.Handle(new LoginUserCommand("alice", "wrong"));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("User.BadRequest");
        JwtTokenService.DidNotReceiveWithAnyArgs().GenerateAccessToken(default!);
        await UnitOfWork.DidNotReceiveWithAnyArgs().SaveEntitiesAsync(default);
    }

    [Fact]
    public async Task Handle_VerifiesPasswordAgainstStoredHash()
    {
        var (user, _) = CreateUserWithToken();
        UserRepository.GetByUsername("alice", Arg.Any<CancellationToken>()).Returns(user);
        PasswordHasher.VerifyPassword(Arg.Any<string>(), Arg.Any<string>()).Returns(true);
        var sut = CreateSut();

        await sut.Handle(new LoginUserCommand("alice", "pwd"));

        PasswordHasher.Received(1).VerifyPassword("pwd", PasswordHash);
    }

    [Fact]
    public async Task Handle_DoesNotCheckUsernameUniqueness_OnlyLookup()
    {
        // логин не должен звать ExistByUsername — только GetByUsername
        var (user, _) = CreateUserWithToken();
        UserRepository.GetByUsername(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(user);
        PasswordHasher.VerifyPassword(Arg.Any<string>(), Arg.Any<string>()).Returns(true);
        var sut = CreateSut();

        await sut.Handle(new LoginUserCommand("alice", "pwd"));

        await UserRepository.DidNotReceiveWithAnyArgs().ExistByUsername(default!, default);
    }

    [Fact]
    public async Task Handle_GeneratesRefreshTokenForThisUser()
    {
        var (user, _) = CreateUserWithToken();
        UserRepository.GetByUsername(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(user);
        PasswordHasher.VerifyPassword(Arg.Any<string>(), Arg.Any<string>()).Returns(true);
        var sut = CreateSut();

        await sut.Handle(new LoginUserCommand("alice", "pwd"));

        JwtTokenService.Received(1).GenerateRefreshToken(user.Id);
        JwtTokenService.Received(1).GenerateAccessToken(user);
    }

    [Fact]
    public async Task Handle_PassesCancellationToken()
    {
        UserRepository.GetByUsername(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns((User?)null);
        using var cts = new CancellationTokenSource();
        var sut = CreateSut();

        await sut.Handle(new LoginUserCommand("alice", "pwd"), cts.Token);

        await UserRepository.Received(1).GetByUsername("alice", cts.Token);
    }
}