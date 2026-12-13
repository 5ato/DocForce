using DocForce.Domain.Documents;
using DocForce.Share;
using FluentAssertions;

namespace DocForce.UnitTests.Domain.Tests.Documents;

public class VersionDocumentCreateTests
{
    private static readonly Guid DocId = Guid.CreateVersion7();
    private static readonly Guid AuthorId = Guid.CreateVersion7();

    [Fact]
    public void Create_WithValidData_Succeeds()
    {
        var result = VersionDocument.Create(
            DocId, 1, "Title", "Content", AuthorId);

        result.IsSuccess.Should().BeTrue();
        var v = result.Value;
        v.DocumentId.Should().Be(DocId);
        v.Version.Should().Be(1);
        v.Title.Should().Be("Title");
        v.Content.Should().Be("Content");
        v.AuthorId.Should().Be(AuthorId);
        v.ParentVersionId.Should().BeNull();
        v.ProposalId.Should().BeNull();
    }

    [Fact]
    public void Create_TrimsTitle()
    {
        var v = VersionDocument.Create(DocId, 1, "  Title  ", "C", AuthorId).Value;
        v.Title.Should().Be("Title");
    }

    [Fact]
    public void Create_WithParentAndProposal_StoresThem()
    {
        var parent = Guid.CreateVersion7();
        var proposal = Guid.CreateVersion7();

        var v = VersionDocument.Create(DocId, 2, "T", "C", AuthorId, parent, proposal).Value;

        v.ParentVersionId.Should().Be(parent);
        v.ProposalId.Should().Be(proposal);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithEmptyTitle_Fails_BR32(string? title)
    {
        var result = VersionDocument.Create(DocId, 1, title!, "C", AuthorId);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("VersionDocument.Title");
    }

    [Fact]
    public void Create_WithTooShortTitle_Fails_BR32()
    {
        var title = new string('a', Constants.DocumentVersionTitleMinLength - 1);

        var result = VersionDocument.Create(DocId, 1, title, "C", AuthorId);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("VersionDocument.Title");
    }

    [Fact]
    public void Create_WithTooLongTitle_Fails_BR32()
    {
        var title = new string('a', Constants.DocumentVersionTitleMaxLength + 1);

        var result = VersionDocument.Create(DocId, 1, title, "C", AuthorId);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("VersionDocument.Title");
    }

    [Fact]
    public void Create_WithTooLongContent_Fails_BR32()
    {
        var content = new string('a', Constants.DocumentVersionContentMaxLength + 1);

        var result = VersionDocument.Create(DocId, 1, "Title", content, AuthorId);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("VersionDocument.Content");
    }
}