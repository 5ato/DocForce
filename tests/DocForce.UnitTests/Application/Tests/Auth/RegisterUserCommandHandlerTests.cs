using DocForce.Application.Features.Auth.Commands;
using DocForce.Domain.Users;
using DocForce.UnitTests.Application.Base;
using FluentAssertions;
using NSubstitute;

namespace DocForce.UnitTests.Application.Tests.Auth;

public class RegisterUserCommandHandlerTests : AuthHandlerTestBase
{
    private RegisterUserCommandHandler CreateSut() => new(
        UserRepository, UnitOfWork, PasswordHasher, JwtTokenService);

    [Fact]
    public async Task Handle_NewUsername_RegistersAndReturnsTokens_BR01()
    {
        UserRepository.ExistByUsername("alice", Arg.Any<CancellationToken>()).Returns(false);
        var sut = CreateSut();

        var result = await sut.Handle(new RegisterUserCommand("alice", "pwd", "pwd"));

        result.IsSuccess.Should().BeTrue();
        result.Value.AccessToken.Should().Be(AccessToken);
        result.Value.RefreshToken.Should().Be(RawRefreshToken);
        await UserRepository.Received(1).AddAsync(
            Arg.Is<User>(u => u.Username == "alice" && u.PasswordHash == PasswordHash),
            Arg.Any<CancellationToken>());
        await UnitOfWork.Received(1).SaveEntitiesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ExistingUsername_ReturnsConflict_BR01()
    {
        UserRepository.ExistByUsername("alice", Arg.Any<CancellationToken>()).Returns(true);
        var sut = CreateSut();

        var result = await sut.Handle(new RegisterUserCommand("alice", "pwd", "pwd"));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("User.Conflict");
        await UserRepository.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
        await UnitOfWork.DidNotReceiveWithAnyArgs().SaveEntitiesAsync(default);
    }

    [Fact]
    public async Task Handle_HashesPassword_DoesNotStoreRaw()
    {
        UserRepository.ExistByUsername(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(false);
        var sut = CreateSut();

        await sut.Handle(new RegisterUserCommand("alice", "Secret123!", "Secret123!"));

        PasswordHasher.Received(1).HashPassword("Secret123!");
        await UserRepository.Received(1).AddAsync(
            Arg.Is<User>(u => u.PasswordHash == PasswordHash && u.PasswordHash != "Secret123!"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_AddsExactlyOneRefreshTokenToUser()
    {
        UserRepository.ExistByUsername(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(false);
        User? captured = null;
        UserRepository.AddAsync(Arg.Do<User>(u => captured = u), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
        var sut = CreateSut();

        await sut.Handle(new RegisterUserCommand("alice", "pwd", "pwd"));

        captured.Should().NotBeNull();
        captured!.RefreshTokens.Should().ContainSingle();
        captured.RefreshTokens.Single().Token.Should().Be(RawRefreshToken);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Handle_EmptyUsername_ReturnsDomainError(string? username)
    {
        UserRepository.ExistByUsername(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(false);
        var sut = CreateSut();

        var result = await sut.Handle(new RegisterUserCommand(username!, "pwd", "pwd"));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("User.Name.Required");
        await UserRepository.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }

    [Fact]
    public async Task Handle_TooShortUsername_ReturnsDomainError()
    {
        UserRepository.ExistByUsername(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(false);
        var sut = CreateSut();

        var result = await sut.Handle(new RegisterUserCommand("a", "pwd", "pwd"));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("User.Name.TooShort");
    }

    [Fact]
    public async Task Handle_PasswordsMismatch_CurrentlyNotCheckedByHandler_BR02()
    {
        UserRepository.ExistByUsername(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(false);
        var sut = CreateSut();

        var result = await sut.Handle(new RegisterUserCommand("alice", "pwd1", "pwd2"));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("User.Password.NotTheSame");
    }

    [Fact]
    public async Task Handle_PassesCancellationTokenToRepositoryAndUnitOfWork()
    {
        UserRepository.ExistByUsername(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(false);
        using var cts = new CancellationTokenSource();
        var sut = CreateSut();

        await sut.Handle(new RegisterUserCommand("alice", "pwd", "pwd"), cts.Token);

        await UserRepository.Received(1).ExistByUsername("alice", cts.Token);
        await UnitOfWork.Received(1).SaveEntitiesAsync(cts.Token);
    }

    [Fact]
    public async Task Handle_OnDomainFailure_DoesNotGenerateTokens()
    {
        UserRepository.ExistByUsername(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(false);
        var sut = CreateSut();

        await sut.Handle(new RegisterUserCommand("", "pwd", "pwd"));

        JwtTokenService.DidNotReceiveWithAnyArgs().GenerateAccessToken(default!);
        JwtTokenService.DidNotReceiveWithAnyArgs().GenerateRefreshToken(default);
    }
}
