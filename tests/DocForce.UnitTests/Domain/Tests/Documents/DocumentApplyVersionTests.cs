using DocForce.Domain.Documents;
using DocForce.Share;
using DocForce.UnitTests.Domain.Fixtures;
using FluentAssertions;

namespace DocForce.UnitTests.Domain.Tests.Documents;

public class DocumentApplyVersionTests
{
    private static (Document doc, Guid baseVersionId) CreateDocWithV1()
    {
        var doc = DocumentTestData.CreateValid();
        return (doc, doc.CurrentVersionId!.Value);
    }

    [Fact]
    public void ApplyVersion_WithCurrentBase_CreatesV2_BR51()
    {
        var (doc, baseId) = CreateDocWithV1();

        var result = doc.ApplyVersion(
            baseId,
            "New Title",
            "New Content",
            DocumentTestData.OtherUserId,
            DocumentTestData.ProposalId);

        result.IsSuccess.Should().BeTrue();
        var v2 = result.Value;
        v2.Version.Should().Be(2);
        v2.DocumentId.Should().Be(doc.Id);
        v2.Title.Should().Be("New Title");
        v2.Content.Should().Be("New Content");
        v2.AuthorId.Should().Be(DocumentTestData.OtherUserId);
        v2.ProposalId.Should().Be(DocumentTestData.ProposalId);
    }

    [Fact]
    public void ApplyVersion_SetsParentToOldCurrent_BR51()
    {
        var (doc, baseId) = CreateDocWithV1();
        var v1 = doc.Versions.Single();

        var v2 = doc.ApplyVersion(baseId, "T", "C", DocumentTestData.OtherUserId, DocumentTestData.ProposalId).Value;

        v2.ParentVersionId.Should().Be(v1.Id);
    }

    [Fact]
    public void ApplyVersion_SwitchesCurrentVersion_BR51()
    {
        var (doc, baseId) = CreateDocWithV1();

        var v2 = doc.ApplyVersion(baseId, "T", "C", DocumentTestData.OtherUserId, DocumentTestData.ProposalId).Value;

        doc.CurrentVersionId.Should().Be(v2.Id);
        doc.CurrentVersionNumber.Should().Be(2);
        doc.Versions.Should().HaveCount(2);
    }

    [Fact]
    public void ApplyVersion_IncrementsVersionNumberSequentially_Invariant()
    {
        var (doc, baseId) = CreateDocWithV1();

        var v2 = doc.ApplyVersion(baseId, "T2", "C2", DocumentTestData.OtherUserId, Guid.CreateVersion7()).Value;
        var v3 = doc.ApplyVersion(v2.Id, "T3", "C3", DocumentTestData.OtherUserId, Guid.CreateVersion7()).Value;
        var v4 = doc.ApplyVersion(v3.Id, "T4", "C4", DocumentTestData.OtherUserId, Guid.CreateVersion7()).Value;

        doc.Versions.Select(v => v.Version).Should().BeEquivalentTo(new[] { 1, 2, 3, 4 });
        doc.CurrentVersionNumber.Should().Be(4);
        doc.CurrentVersionId.Should().Be(v4.Id);
    }

    [Fact]
    public void ApplyVersion_VersionsAreLinear_Invariant()
    {
        var (doc, baseId) = CreateDocWithV1();

        var v2 = doc.ApplyVersion(baseId, "T2", "C2", DocumentTestData.OtherUserId, Guid.CreateVersion7()).Value;
        var v3 = doc.ApplyVersion(v2.Id, "T3", "C3", DocumentTestData.OtherUserId, Guid.CreateVersion7()).Value;

        var v1 = doc.Versions.Single(v => v.Version == 1);
        v1.ParentVersionId.Should().BeNull();
        v2.ParentVersionId.Should().Be(v1.Id);
        v3.ParentVersionId.Should().Be(v2.Id);
    }

    [Fact]
    public void ApplyVersion_WithStaleBase_ReturnsConflict_BR52()
    {
        var (doc, baseId) = CreateDocWithV1();
        // создаём v2, теперь baseId устарел
        doc.ApplyVersion(baseId, "T2", "C2", DocumentTestData.OtherUserId, Guid.CreateVersion7());

        var result = doc.ApplyVersion(
            baseId, "T3", "C3", DocumentTestData.OtherUserId, Guid.CreateVersion7());

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Document.BaseVersion");
        doc.CurrentVersionNumber.Should().Be(2, "новая версия не должна создаваться");
        doc.Versions.Should().HaveCount(2);
    }

    [Fact]
    public void ApplyVersion_WithRandomBase_ReturnsConflict_BR52()
    {
        var (doc, _) = CreateDocWithV1();

        var result = doc.ApplyVersion(
            Guid.CreateVersion7(), "T", "C", DocumentTestData.OtherUserId, Guid.CreateVersion7());

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Document.BaseVersion");
    }

    [Fact]
    public void ApplyVersion_OnDeletedDocument_Fails_BR34()
    {
        var (doc, baseId) = CreateDocWithV1();
        doc.Delete();

        var result = doc.ApplyVersion(
            baseId, "T", "C", DocumentTestData.OtherUserId, Guid.CreateVersion7());

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Document.Delete");
        doc.Versions.Should().HaveCount(1);
    }

    [Fact]
    public void ApplyVersion_WithInvalidTitle_FailsAndKeepsState_BR32()
    {
        var (doc, baseId) = CreateDocWithV1();
        var currentBefore = doc.CurrentVersionId;

        var result = doc.ApplyVersion(
            baseId, "", "C", DocumentTestData.OtherUserId, Guid.CreateVersion7());

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("VersionDocument.Title");
        doc.CurrentVersionId.Should().Be(currentBefore, "при ошибке состояние не должно меняться");
        doc.Versions.Should().HaveCount(1);
    }

    [Fact]
    public void ApplyVersion_WithInvalidContent_FailsAndKeepsState_BR32()
    {
        var (doc, baseId) = CreateDocWithV1();
        var content = new string('a', Constants.DocumentVersionContentMaxLength + 1);

        var result = doc.ApplyVersion(
            baseId, "Valid Title", content, DocumentTestData.OtherUserId, Guid.CreateVersion7());

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("VersionDocument.Content");
        doc.Versions.Should().HaveCount(1);
    }

    [Fact]
    public void ApplyVersion_UpdatesTimestamp()
    {
        var (doc, baseId) = CreateDocWithV1();
        var before = doc.UpdatedAt;

        doc.ApplyVersion(baseId, "T", "C", DocumentTestData.OtherUserId, Guid.CreateVersion7());

        doc.UpdatedAt.Should().BeOnOrAfter(before);
    }

    [Fact]
    public void ApplyVersion_EachVersionHasDistinctProposalId_Invariant()
    {
        var (doc, baseId) = CreateDocWithV1();
        var p2 = Guid.CreateVersion7();
        var p3 = Guid.CreateVersion7();

        var v2 = doc.ApplyVersion(baseId, "T2", "C2", DocumentTestData.OtherUserId, p2).Value;
        doc.ApplyVersion(v2.Id, "T3", "C3", DocumentTestData.OtherUserId, p3);

        doc.Versions.Single(v => v.Version == 1).ProposalId.Should().BeNull();
        doc.Versions.Single(v => v.Version == 2).ProposalId.Should().Be(p2);
        doc.Versions.Single(v => v.Version == 3).ProposalId.Should().Be(p3);
    }
}
