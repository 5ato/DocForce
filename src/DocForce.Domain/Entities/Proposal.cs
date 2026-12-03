using DocForce.Domain.Common;
using DocForce.Domain.Enums;

namespace DocForce.Domain.Entities;

public class Proposal : BaseAuditableEntity
{
    public Guid DocumentId { get; private set; }
    public Guid BaseVersionId { get; private set; }
    public Guid AuthorId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Content { get; private set; } = string.Empty;
    public string? Description { get; private set; } = string.Empty;
    public ProposalStatus Status { get; private set; } = ProposalStatus.Open;
    public DateTime ExpiresAt { get; private set; }
    public DateTime? ClosedAt { get; private set; }

    public Document? Document { get; private set; }
    public VersionDocument? BaseVersion { get; private set; }
    public User? Author { get; private set; }
    public IList<ProposalVote> Votes { get; private set; } = [];

    private Proposal() { }
}
