using DocForce.UnitTests.Domain.Fixtures;
using FluentAssertions;

namespace DocForce.UnitTests.Domain.Tests.Documents;

public class DocumentDeleteTests
{
    [Fact]
    public void Delete_ActiveDocument_SetsDeletedAt_BR34()
    {
        var doc = DocumentTestData.CreateValid();

        var result = doc.Delete();

        result.IsSuccess.Should().BeTrue();
        doc.DeletedAt.Should().NotBeNull();
        doc.DeletedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(2));
    }

    [Fact]
    public void Delete_UpdatesTimestamp()
    {
        var doc = DocumentTestData.CreateValid();
        var before = doc.UpdatedAt;

        doc.Delete();

        doc.UpdatedAt.Should().BeOnOrAfter(before);
    }

    [Fact]
    public void Delete_AlreadyDeleted_Fails_BR34()
    {
        var doc = DocumentTestData.CreateValid();
        doc.Delete();

        var result = doc.Delete();

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Document.Delete");
    }

    [Fact]
    public void Delete_DoesNotRemoveVersions_BR33()
    {
        var doc = DocumentTestData.CreateValid();
        doc.Delete();

        doc.Versions.Should().HaveCount(1, "версии неизменяемы и не удаляются");
        doc.CurrentVersionId.Should().NotBeNull();
    }

    [Fact]
    public void Delete_SoftOnly_KeepsDocumentRetrievable()
    {
        var doc = DocumentTestData.CreateValid();
        doc.Delete();

        // агрегат не «исчезает» — только помечается
        doc.Id.Should().NotBe(Guid.Empty);
        doc.Slug.Should().Be(DocumentTestData.ValidSlug);
    }
}
