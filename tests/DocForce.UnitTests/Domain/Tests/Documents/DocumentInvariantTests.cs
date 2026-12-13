using DocForce.UnitTests.Domain.Fixtures;
using FluentAssertions;

namespace DocForce.UnitTests.Domain.Tests.Documents;

public class DocumentInvariantTests
{
    [Fact]
    public void Invariant_CurrentVersionIdPointsToExistingVersionOfSameDocument()
    {
        var doc = DocumentTestData.CreateValid();
        doc.ApplyVersion(doc.CurrentVersionId!.Value, "T2", "C2", DocumentTestData.OtherUserId, Guid.CreateVersion7());

        doc.CurrentVersionId.Should().NotBeNull();
        var current = doc.Versions.Single(v => v.Id == doc.CurrentVersionId);
        current.DocumentId.Should().Be(doc.Id);
    }

    [Fact]
    public void Invariant_VersionNumbersAreUniqueAndContiguous()
    {
        var doc = DocumentTestData.CreateValid();
        var currentId = doc.CurrentVersionId!.Value;
        for (var i = 2; i <= 5; i++)
        {
            var v = doc.ApplyVersion(currentId, $"T{i}", "C", DocumentTestData.OtherUserId, Guid.CreateVersion7()).Value;
            currentId = v.Id;
        }

        var numbers = doc.Versions.Select(v => v.Version).OrderBy(n => n).ToList();
        numbers.Should().Equal(1, 2, 3, 4, 5);
        numbers.Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public void Invariant_EveryVersionExceptFirstHasProposalAndParent()
    {
        var doc = DocumentTestData.CreateValid();
        var v2 = doc.ApplyVersion(doc.CurrentVersionId!.Value, "T2", "C2", DocumentTestData.OtherUserId, Guid.CreateVersion7()).Value;
        doc.ApplyVersion(v2.Id, "T3", "C3", DocumentTestData.OtherUserId, Guid.CreateVersion7());

        doc.Versions.Single(v => v.Version == 1).ProposalId.Should().BeNull();

        foreach (var v in doc.Versions.Where(v => v.Version > 1))
        {
            v.ProposalId.Should().NotBeNull($"v{v.Version} должна быть порождена предложением");
            v.ParentVersionId.Should().NotBeNull($"v{v.Version} должна иметь родителя");
        }
    }

    [Fact]
    public void Invariant_AllVersionsBelongToSameDocument()
    {
        var doc = DocumentTestData.CreateValid();
        var v2 = doc.ApplyVersion(doc.CurrentVersionId!.Value, "T2", "C2", DocumentTestData.OtherUserId, Guid.CreateVersion7()).Value;
        doc.ApplyVersion(v2.Id, "T3", "C3", DocumentTestData.OtherUserId, Guid.CreateVersion7());

        doc.Versions.Should().OnlyContain(v => v.DocumentId == doc.Id);
    }

    [Fact]
    public void Invariant_DeletedDocumentDoesNotAcceptNewVersions()
    {
        var doc = DocumentTestData.CreateValid();
        var baseId = doc.CurrentVersionId!.Value;
        doc.Delete();

        var result = doc.ApplyVersion(baseId, "T", "C", DocumentTestData.OtherUserId, Guid.CreateVersion7());

        result.IsFailure.Should().BeTrue();
        doc.Versions.Should().HaveCount(1);
    }
}
