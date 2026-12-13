using DocForce.Domain.Communities;
using DocForce.Share;
using DocForce.UnitTests.Domain.Fixtures;
using FluentAssertions;

namespace DocForce.UnitTests.Domain.Tests.Communities;

public class CommunityCreateTests
{
    [Fact]
    public void Create_WithValidName_CreatesCommunity()
    {
        var result = Community.Create("My Team", CommunityTestData.OwnerId);

        result.IsSuccess.Should().BeTrue();
        result.Value.Name.Should().Be("My Team");
        result.Value.OwnerId.Should().Be(CommunityTestData.OwnerId);
        result.Value.Id.Should().NotBe(Guid.Empty);
    }

    [Fact]
    public void Create_AssignsOwnerAsActiveMaintainerMember_BR10()
    {
        var community = CommunityTestData.CreateValidCommunity();

        var ownerMember = community.Members.Single(m => m.UserId == CommunityTestData.OwnerId);

        ownerMember.IsActive.Should().BeTrue();
        ownerMember.CommunityId.Should().Be(community.Id);

        var maintainerRole = community.Roles.Single(r => r.Name == Role.Maintainer);
        ownerMember.RoleId.Should().Be(maintainerRole.Id);
    }

    [Fact]
    public void Create_CreatesExactlyThreeSystemRoles_BR11()
    {
        var community = CommunityTestData.CreateValidCommunity();

        community.Roles.Should().HaveCount(3);
        community.Roles.Select(r => r.Name)
            .Should().BeEquivalentTo(Role.Reader, Role.Contributor, Role.Maintainer);
    }

    [Fact]
    public void Create_SystemRolesHavePermissionsFromDefaultMapping_BR11()
    {
        var community = CommunityTestData.CreateValidCommunity();

        foreach (var role in community.Roles)
        {
            var expected = Role.DefaultRolesToPermissions[role.Name];
            role.PermissionRoles.Select(pr => pr.PermissionId)
                .Should().BeEquivalentTo(expected, $"роль {role.Name} должна получить разрешения по умолчанию");
        }
    }

    [Fact]
    public void Create_OwnerIsSingleMember()
    {
        var community = CommunityTestData.CreateValidCommunity();

        community.Members.Should().HaveCount(1);
        community.Members.Single().UserId.Should().Be(CommunityTestData.OwnerId);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Create_WithoutName_Fails_BR10(string? name)
    {
        var result = Community.Create(name!, CommunityTestData.OwnerId);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Community.Name.Required");
    }

    [Fact]
    public void Create_WithTooShortName_Fails()
    {
        var name = new string('a', Constants.CommunityNameMinLength - 1);

        var result = Community.Create(name, CommunityTestData.OwnerId);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Community.Name.ToShort");
    }

    [Fact]
    public void Create_WithTooLongName_Fails()
    {
        var name = new string('a', Constants.CommunityNameMaxLength + 1);

        var result = Community.Create(name, CommunityTestData.OwnerId);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Community.Name.TooLong");
    }

    [Fact]
    public void Create_WithBoundaryNameLengths_Succeeds()
    {
        var min = new string('a', Constants.CommunityNameMinLength);
        var max = new string('a', Constants.CommunityNameMaxLength);

        Community.Create(min, CommunityTestData.OwnerId).IsSuccess.Should().BeTrue();
        Community.Create(max, CommunityTestData.OwnerId).IsSuccess.Should().BeTrue();
    }
}