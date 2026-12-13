using DocForce.Share;
using DocForce.UnitTests.Domain.Fixtures;
using FluentAssertions;

namespace DocForce.UnitTests.Domain.Tests.Communities;

public class CommunityChangeNameTests
{
    [Fact]
    public void ChangeName_WithValidName_UpdatesNameAndTimestamp()
    {
        var community = CommunityTestData.CreateValidCommunity();
        var before = community.UpdatedAt;

        var result = community.ChangeName("New Name");

        result.IsSuccess.Should().BeTrue();
        community.Name.Should().Be("New Name");
        community.UpdatedAt.Should().BeOnOrAfter(before);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void ChangeName_Empty_Fails(string? name)
    {
        var community = CommunityTestData.CreateValidCommunity();

        var result = community.ChangeName(name!);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Community.Name.Required");
        community.Name.Should().Be("Test Community", "имя не должно измениться при ошибке");
    }

    [Fact]
    public void ChangeName_TooLong_Fails()
    {
        var community = CommunityTestData.CreateValidCommunity();

        var result = community.ChangeName(new string('a', Constants.CommunityNameMaxLength + 1));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Community.Name.TooLong");
    }

    [Fact]
    public void ChangeName_TooShort_Fails()
    {
        var community = CommunityTestData.CreateValidCommunity();

        var result = community.ChangeName(new string('a', Constants.CommunityNameMinLength - 1));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Community.Name.ToShort");
    }
}
