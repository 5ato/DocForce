using DocForce.Domain.Documents;
using DocForce.Share;
using DocForce.UnitTests.Domain.Fixtures;
using FluentAssertions;

namespace DocForce.UnitTests.Domain.Tests.Documents;

public class DocumentCreateTests
{
    [Fact]
    public void Create_WithValidData_CreatesDocument_BR30()
    {
        var result = Document.Create(
            DocumentTestData.OwnerId,
            DocumentTestData.CommunityId,
            DocumentTestData.ValidSlug,
            DocumentTestData.ValidTitle,
            DocumentTestData.ValidContent);

        result.IsSuccess.Should().BeTrue();
        var doc = result.Value;
        doc.Id.Should().NotBe(Guid.Empty);
        doc.OwnerId.Should().Be(DocumentTestData.OwnerId);
        doc.CommunityId.Should().Be(DocumentTestData.CommunityId);
        doc.Slug.Should().Be(DocumentTestData.ValidSlug);
        doc.DeletedAt.Should().BeNull();
    }

    [Fact]
    public void Create_ImmediatelyCreatesV1_BR30()
    {
        var doc = DocumentTestData.CreateValid();

        doc.Versions.Should().HaveCount(1);
        doc.Versions.Single().Version.Should().Be(1);
        doc.CurrentVersionNumber.Should().Be(1);
        doc.CurrentVersionId.Should().Be(doc.Versions.Single().Id);
    }

    [Fact]
    public void Create_V1_HasNoParentAndNoProposal_BR30()
    {
        var doc = DocumentTestData.CreateValid();
        var v1 = doc.Versions.Single();

        v1.ParentVersionId.Should().BeNull("у v1 нет родителя");
        v1.ProposalId.Should().BeNull("v1 создаётся без согласования");
        v1.DocumentId.Should().Be(doc.Id);
        v1.AuthorId.Should().Be(DocumentTestData.OwnerId);
        v1.Title.Should().Be(DocumentTestData.ValidTitle);
        v1.Content.Should().Be(DocumentTestData.ValidContent);
    }

    [Fact]
    public void Create_CurrentVersionIdPointsToExistingVersion_Invariant()
    {
        var doc = DocumentTestData.CreateValid();

        doc.CurrentVersionId.Should().NotBeNull();
        doc.Versions.Should().ContainSingle(v => v.Id == doc.CurrentVersionId);
    }

    [Theory]
    [InlineData("deploy-guide")]
    [InlineData("deploy")]
    [InlineData("a")]
    [InlineData("a1")]
    [InlineData("v2-api")]
    [InlineData("guide-2024-01")]
    public void Create_WithValidSlug_Succeeds_BR31(string slug)
    {
        var result = Document.Create(
            DocumentTestData.OwnerId, DocumentTestData.CommunityId,
            slug, DocumentTestData.ValidTitle, DocumentTestData.ValidContent);

        result.IsSuccess.Should().BeTrue($"slug '{slug}' должен быть допустим");
        result.Value.Slug.Should().Be(slug);
    }

    [Theory]
    [InlineData("deploy_guide")]      // подчёркивание
    [InlineData("deploy guide")]      // пробел
    [InlineData("-deploy")]           // ведущий дефис
    [InlineData("deploy-")]           // хвостовой дефис
    [InlineData("deploy--guide")]     // двойной дефис
    [InlineData("deploy.guide")]      // точка
    [InlineData("deploy/guide")]      // слэш
    [InlineData("deploy@guide")]      // спецсимвол
    [InlineData("привет")]            // кириллица
    [InlineData("")]
    public void Create_WithInvalidSlug_Fails_BR31(string slug)
    {
        var result = Document.Create(
            DocumentTestData.OwnerId, DocumentTestData.CommunityId,
            slug, DocumentTestData.ValidTitle, DocumentTestData.ValidContent);

        result.IsFailure.Should().BeTrue($"slug '{slug}' должен быть отклонён");
        result.Error!.Code.Should().Be("Document.Slug");
    }

    [Fact]
    public void Create_NormalizesSlugToLowerCase_BR31()
    {
        var doc = DocumentTestData.CreateValid(slug: "Deploy-Guide");
        doc.Slug.Should().Be("deploy-guide", "slug нормализуется к нижнему регистру");
    }

    [Fact]
    public void Create_TrimsSlug_BR31()
    {
        var doc = DocumentTestData.CreateValid(slug: "  deploy-guide  ");
        doc.Slug.Should().Be("deploy-guide");
    }

    [Fact]
    public void Create_WithTooLongSlug_Fails_BR31()
    {
        var slug = new string('a', Constants.DocumentSlugMaxLength + 1);

        var result = Document.Create(
            DocumentTestData.OwnerId, DocumentTestData.CommunityId,
            slug, DocumentTestData.ValidTitle, DocumentTestData.ValidContent);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Document.Slug");
    }

    [Fact]
    public void Create_WithBoundarySlugLength_Succeeds_BR31()
    {
        var slug = new string('a', Constants.DocumentSlugMaxLength);

        var result = Document.Create(
            DocumentTestData.OwnerId, DocumentTestData.CommunityId,
            slug, DocumentTestData.ValidTitle, DocumentTestData.ValidContent);

        result.IsSuccess.Should().BeTrue();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithEmptyOrWhitespaceTitle_Fails_BR32(string? title)
    {
        var result = Document.Create(
            DocumentTestData.OwnerId, DocumentTestData.CommunityId,
            DocumentTestData.ValidSlug, title!, DocumentTestData.ValidContent);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("VersionDocument.Title");
    }

    [Fact]
    public void Create_WithTooShortTitle_Fails_BR32()
    {
        var title = new string('a', Constants.DocumentVersionTitleMinLength - 1);

        var result = Document.Create(
            DocumentTestData.OwnerId, DocumentTestData.CommunityId,
            DocumentTestData.ValidSlug, title, DocumentTestData.ValidContent);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("VersionDocument.Title");
    }

    [Fact]
    public void Create_WithTooLongTitle_Fails_BR32()
    {
        var title = new string('a', Constants.DocumentVersionTitleMaxLength + 1);

        var result = Document.Create(
            DocumentTestData.OwnerId, DocumentTestData.CommunityId,
            DocumentTestData.ValidSlug, title, DocumentTestData.ValidContent);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("VersionDocument.Title");
    }

    [Fact]
    public void Create_WithTooLongContent_Fails_BR32()
    {
        var content = new string('a', Constants.DocumentVersionContentMaxLength + 1);

        var result = Document.Create(
            DocumentTestData.OwnerId, DocumentTestData.CommunityId,
            DocumentTestData.ValidSlug, DocumentTestData.ValidTitle, content);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("VersionDocument.Content");
    }

    [Fact]
    public void Create_WithBoundaryTitleAndContentLengths_Succeeds_BR32()
    {
        var title = new string('a', Constants.DocumentVersionTitleMaxLength);
        var content = new string('a', Constants.DocumentVersionContentMaxLength);

        var result = Document.Create(
            DocumentTestData.OwnerId, DocumentTestData.CommunityId,
            DocumentTestData.ValidSlug, title, content);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void Create_WhenVersionFails_DoesNotCreateDocument()
    {
        // невалидный заголовок → версия не создаётся → документ не возвращается
        var result = Document.Create(
            DocumentTestData.OwnerId, DocumentTestData.CommunityId,
            DocumentTestData.ValidSlug, "", DocumentTestData.ValidContent);

        result.IsFailure.Should().BeTrue();
    }
}
