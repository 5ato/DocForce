using DocForce.Domain.Common;
using DocForce.Domain.Common.Errors;
using DocForce.Share;
using System.Text.RegularExpressions;

namespace DocForce.Domain.Documents;

public class Document : AggregateRoot
{
    public static readonly Regex SlugRegex = new("^[a-z0-9]+(?:-[a-z0-9]+)*$", RegexOptions.Compiled);

    public Guid OwnerId { get; private set; }
    public Guid CommunityId { get; private set; }
    public string Slug { get; private set; } = string.Empty;
    public Guid? CurrentVersionId { get; private set; }
    public int CurrentVersionNumber { get; private set; }
    public DateTime? DeletedAt { get; private set; }

    private readonly List<VersionDocument> _versions = [];
    public IReadOnlyList<VersionDocument> Versions => _versions;

    private Document() { }

    private Document(Guid ownerId, Guid communityId, string slug)
    {
        var now = DateTime.UtcNow;

        Id = Guid.CreateVersion7();
        CreatedAt = now;
        UpdatedAt = now;

        OwnerId = ownerId;
        CommunityId = communityId;
        Slug = slug;
        CurrentVersionNumber = 1;
    }

    public Result Delete()
    {
        if (DeletedAt != null)
            return Result.Failure(DocumentError.AlreadyDeleted());

        DeletedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;

        return Result.Success();
    }

    public Result<VersionDocument> ApplyVersion(Guid baseVersionId, string title, string content, Guid authorId, Guid proposalId)
    {
        if (DeletedAt != null)
            return Result.Failure<VersionDocument>(DocumentError.AlreadyDeleted());
        if (CurrentVersionId != baseVersionId)
            return Result.Failure<VersionDocument>(new ConflictError("Document.BaseVersion", "BaseVersionId not equals CurrentVersionId"));

        var newVersionResult = VersionDocument.Create(Id, CurrentVersionNumber + 1, title, content, authorId, CurrentVersionId, proposalId);
        if (newVersionResult.IsFailure)
            return newVersionResult;

        var version = newVersionResult.Value;
        _versions.Add(version);
        CurrentVersionId = version.Id;
        CurrentVersionNumber = version.Version;
        UpdatedAt = DateTime.UtcNow;

        return Result.Success(version);
    }

    public static Result<Document> Create(
        Guid ownerId, Guid communityId, string slug, string title, string content)
    {
        var normalized = (slug ?? string.Empty).Trim().ToLowerInvariant();

        if (!SlugRegex.IsMatch(normalized))
            return Result.Failure<Document>(DocumentError.SlugInvalid());

        if (normalized.Length > Constants.DocumentSlugMaxLength)
            return Result.Failure<Document>(DocumentError.SlugTooLong());

        var document = new Document(ownerId, communityId, normalized);

        var newVersionResult = VersionDocument.Create(document.Id, 1, title, content, ownerId);
        if (newVersionResult.IsFailure)
            return Result.Failure<Document>(newVersionResult.Error!);

        var newVersion = newVersionResult.Value;

        document._versions.Add(newVersion);
        document.CurrentVersionId = newVersion.Id;
        document.CurrentVersionNumber = 1;

        return document;
    }
}
