using DocForce.Domain.Common;

namespace DocForce.Domain.Entities;

public class VersionDocument : BaseAuditableEntity
{
    public Guid DocumentId { get; private set; }
    public int Version { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Content { get; private set; } = string.Empty;
    public Guid AuthorId { get; private set; }
    public Guid? ParentVersionId { get; private set; }
    public Guid ProposalId { get; private set; }

    public Document? Document { get; private set; }
    public User? Author { get; private set; }
    public VersionDocument? ParentVersion { get; private set; }
    public Proposal? Proposal { get; private set; }
    public IList<VersionDocument> ChildVersions { get; private set; } = [];
    public IList<Proposal> Proposals { get; private set; } = []; // абсолютно все решения, которые были созданы на основе этой версии документа

    private VersionDocument() { }
}
