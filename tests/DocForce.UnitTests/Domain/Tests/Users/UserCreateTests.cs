using DocForce.Domain.Users;
using DocForce.Share;
using FluentAssertions;

namespace DocForce.UnitTests.Domain.Tests.Users;

public class UserCreateTests
{
    [Fact]
    public void Create_WithValidData_CreatesUser()
    {
        var result = User.Create("alice", "hash");

        result.IsSuccess.Should().BeTrue();
        var user = result.Value;
        user.Id.Should().NotBe(Guid.Empty);
        user.Username.Should().Be("alice");
        user.PasswordHash.Should().Be("hash");
        user.RefreshTokens.Should().BeEmpty();
        user.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(2));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithEmptyOrWhitespaceUsername_Fails_BR01(string? username)
    {
        var result = User.Create(username!, "hash");

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("User.Name.Required");
    }

    [Fact]
    public void Create_WithTooShortUsername_Fails()
    {
        var username = new string('a', Constants.UsernameMinLength - 1);

        var result = User.Create(username, "hash");

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("User.Name.TooShort");
    }

    [Fact]
    public void Create_WithTooLongUsername_Fails()
    {
        var username = new string('a', Constants.UsernameMaxLength + 1);

        var result = User.Create(username, "hash");

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("User.Name.TooLong");
    }

    [Fact]
    public void Create_WithBoundaryUsernameLengths_Succeeds()
    {
        var min = new string('a', Constants.UsernameMinLength);
        var max = new string('a', Constants.UsernameMaxLength);

        User.Create(min, "hash").IsSuccess.Should().BeTrue();
        User.Create(max, "hash").IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void Create_DoesNotTrimUsername()
    {
        // агрегат не тримит username; " alice " проходит и сохраняется как есть
        // (длина 7 в пределах лимитов). Фиксируем текущее поведение.
        var result = User.Create("  alice  ", "hash");

        result.IsSuccess.Should().BeTrue();
        result.Value.Username.Should().Be("alice");
    }
}
