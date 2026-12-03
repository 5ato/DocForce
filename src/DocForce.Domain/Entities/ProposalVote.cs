using DocForce.Domain.Common;
using DocForce.Domain.Enums;

namespace DocForce.Domain.Entities;

public class ProposalVote : BaseAuditableEntity
{
    public Guid ProposalId { get; private set; }
    public Guid UserId { get; private set; }
    public VoteDecision Decision { get; private set; } = VoteDecision.Pending;
    public string? Comment { get; private set; } = string.Empty;
    public DateTime? DecidedAt { get; private set; }

    public Proposal? Proposal { get; private set; }
    public User? User { get; private set; }

    private ProposalVote() { }
}
