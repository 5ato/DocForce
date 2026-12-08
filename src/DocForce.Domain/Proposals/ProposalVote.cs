using DocForce.Domain.Common;

namespace DocForce.Domain.Proposals;

public class ProposalVote : BaseAuditableEntity
{
    public Guid ProposalId { get; private set; }
    public Guid UserId { get; private set; }
    public VoteDecision Decision { get; private set; } = VoteDecision.Pending;
    public string? Comment { get; private set; } = string.Empty;
    public DateTime? DecidedAt { get; private set; }

    public bool IsPending => Decision == VoteDecision.Pending;

    private ProposalVote() { }

    private ProposalVote(Guid proposalId, Guid userId)
    {
        var now = DateTime.UtcNow;

        Id = Guid.CreateVersion7();
        CreatedAt = now;
        UpdatedAt = now;

        ProposalId = proposalId;
        UserId = userId;
        Decision = VoteDecision.Pending;
    }

    public Result Decide(VoteDecision decision, string? comment = null)
    {
        if (!IsPending)
            return Result.Failure(ProposalError.AlreadyVoted());

        if (decision is not (VoteDecision.Approve or VoteDecision.Reject))
            return Result.Failure(ProposalError.InvalidDecision());

        Decision = decision;
        Comment = comment?.Trim();
        DecidedAt = DateTime.UtcNow;

        return Result.Success();
    }

    public static ProposalVote Create(Guid proposalId, Guid userId)
    {
        return new ProposalVote(proposalId, userId);
    }
}
