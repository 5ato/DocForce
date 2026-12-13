using DocForce.Share;
using DocForce.UnitTests.Domain.Fixtures;
using FluentAssertions;

namespace DocForce.UnitTests.Domain.Tests.Communities;

public class CommunityRoleTests
{
    [Fact]
    public void AddRole_UniqueName_AddsRole()
    {
        var community = CommunityTestData.CreateValidCommunity();

        var result = community.AddRole("Auditor");

        result.IsSuccess.Should().BeTrue();
        community.Roles.Should().ContainSingle(r => r.Name == "Auditor");
    }

    [Fact]
    public void AddRole_DuplicateName_CaseInsensitive_Fails()
    {
        var community = CommunityTestData.CreateValidCommunity();

        var result = community.AddRole("reader");

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Community.Roles.Already");
    }

    [Fact]
    public void AddRole_WhenLimitReached_Fails_BR15()
    {
        var community = CommunityTestData.CreateValidCommunity();

        var i = 0;
        while (community.Roles.Count < Constants.CommunityMaxRoles)
            community.AddRole($"Role{i++}").IsSuccess.Should().BeTrue();

        var overflow = community.AddRole("OneMoreRole");

        overflow.IsFailure.Should().BeTrue();
        overflow.Error!.Code.Should().Be("Community.Roles.Overflow");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void AddRole_WithoutName_Fails(string? name)
    {
        var community = CommunityTestData.CreateValidCommunity();

        var result = community.AddRole(name!);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Role.Name.Required");
    }

    [Fact]
    public void AddRole_TooLongName_Fails()
    {
        var community = CommunityTestData.CreateValidCommunity();

        var result = community.AddRole(new string('a', Constants.RoleNameMaxLength + 1));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Role.Name.TooLong");
    }
}
