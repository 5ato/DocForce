using DocForce.Domain.Documents;
using FluentAssertions;

namespace DocForce.UnitTests.Domain.Fixtures;

public static class DocumentTestData
{
    public static readonly Guid OwnerId = Guid.CreateVersion7();
    public static readonly Guid CommunityId = Guid.CreateVersion7();
    public static readonly Guid OtherUserId = Guid.CreateVersion7();
    public static readonly Guid ProposalId = Guid.CreateVersion7();

    public const string ValidSlug = "deploy-guide";
    public const string ValidTitle = "Deploy Guide";
    public const string ValidContent = "# Deploy\nStep 1...";

    public static Document CreateValid(
        Guid? ownerId = null,
        Guid? communityId = null,
        string slug = ValidSlug,
        string title = ValidTitle,
        string content = ValidContent)
    {
        var result = Document.Create(
            ownerId ?? OwnerId,
            communityId ?? CommunityId,
            slug,
            title,
            content);

        result.IsSuccess.Should().BeTrue("валидный документ должен создаваться");
        return result.Value;
    }

    /// <summary>Возвращает текущую версию документа (v1 после создания).</summary>
    public static VersionDocument CurrentVersion(this Document document)
        => document.Versions.Single(v => v.Id == document.CurrentVersionId);
}