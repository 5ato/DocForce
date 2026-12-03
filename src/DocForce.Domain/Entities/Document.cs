using DocForce.Domain.Common;

namespace DocForce.Domain.Entities;

public class Document : BaseAuditableEntity
{
    public Guid OwnerId { get; private set; }
    public Guid CommunityId { get; private set; }
    public string Slug { get; private set; } = string.Empty;
    public Guid CurrentVersionId { get; private set; }
    public DateTime? DeletedAt { get; private set; }

    public User? Owner { get; private set; }
    public Community? Community { get; private set; }
    public VersionDocument? CurrentVersion { get; private set; }
    public IList<VersionDocument> Versions { get; private set; } = [];
    public IList<Proposal> Proposals { get; private set; } = [];

    private Document() { }
}
