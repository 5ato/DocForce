using DocForce.Share;
using DocForce.UnitTests.Domain.Fixtures;
using FluentAssertions;

namespace DocForce.UnitTests.Domain.Tests.Users;

public class UserSetUsernameTests
{
    [Fact]
    public void SetUsername_Valid_UpdatesAndTimestamp()
    {
        var user = UserTestData.CreateValid("alice");
        var before = user.UpdatedAt;

        var result = user.SetUsername("bob");

        result.IsSuccess.Should().BeTrue();
        user.Username.Should().Be("bob");
        user.UpdatedAt.Should().BeOnOrAfter(before);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void SetUsername_Empty_Fails(string? username)
    {
        var user = UserTestData.CreateValid("alice");

        var result = user.SetUsername(username!);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("User.Name.Required");
        user.Username.Should().Be("alice", "при ошибке имя не меняется");
    }

    [Fact]
    public void SetUsername_TooShort_Fails()
    {
        var user = UserTestData.CreateValid("alice");

        var result = user.SetUsername(new string('a', Constants.UsernameMinLength - 1));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("User.Name.TooShort");
        user.Username.Should().Be("alice");
    }

    [Fact]
    public void SetUsername_TooLong_Fails()
    {
        var user = UserTestData.CreateValid("alice");

        var result = user.SetUsername(new string('a', Constants.UsernameMaxLength + 1));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("User.Name.TooLong");
        user.Username.Should().Be("alice");
    }

    [Fact]
    public void SetUsername_SameValue_NoOp()
    {
        var user = UserTestData.CreateValid("alice");
        var before = user.UpdatedAt;

        var result = user.SetUsername("alice");

        result.IsSuccess.Should().BeTrue();
        user.Username.Should().Be("alice");
        user.UpdatedAt.Should().BeOnOrAfter(before);
    }
}
