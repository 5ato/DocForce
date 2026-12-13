using DocForce.Domain.Common;
using DocForce.Share;

namespace DocForce.Domain.Documents;

public class VersionDocument : BaseAuditableEntity
{
    public Guid DocumentId { get; private set; }
    public int Version { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Content { get; private set; } = string.Empty;
    public Guid AuthorId { get; private set; }
    public Guid? ParentVersionId { get; private set; }
    public Guid? ProposalId { get; private set; }

    private VersionDocument() { }

    private VersionDocument(
        Guid documentId, int version, string title, string content, Guid authorId, Guid? parentVersionId, Guid? proposalId)
    {
        var now = DateTime.UtcNow;

        Id = Guid.CreateVersion7();
        CreatedAt = now;
        UpdatedAt = now;

        DocumentId = documentId;
        Version = version;
        Title = title;
        Content = content;

        AuthorId = authorId;
        ParentVersionId = parentVersionId;
        ProposalId = proposalId;
    }

    public static Result<VersionDocument> Create(
        Guid documentId, int version, string title, string content, Guid authorId, Guid? parentVersionId = null, Guid? proposalId = null)
    {
        if (title == null)
            return Result.Failure<VersionDocument>(DocumentError.TitleTooShort());

        title = title.Trim();
        if (string.IsNullOrWhiteSpace(title) || title.Length < Constants.DocumentVersionTitleMinLength)
            return Result.Failure<VersionDocument>(DocumentError.TitleTooShort());

        if (title.Length > Constants.DocumentVersionTitleMaxLength)
            return Result.Failure<VersionDocument>(DocumentError.TitleTooLong());

        if (content.Length > Constants.DocumentVersionContentMaxLength)
            return Result.Failure<VersionDocument>(DocumentError.ContentTooLong());

        return new VersionDocument(documentId, version, title, content, authorId, parentVersionId, proposalId);
    }
}
