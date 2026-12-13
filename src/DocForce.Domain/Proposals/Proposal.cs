using DocForce.Domain.Common;
using DocForce.Share;

namespace DocForce.Domain.Proposals;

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

    public bool IsOpen => Status == ProposalStatus.Open;

    private readonly List<ProposalVote> _votes = [];
    public IReadOnlyList<ProposalVote> Votes => _votes;

    private Proposal() { }

    private Proposal(
        Guid documentId, 
        Guid baseVersionId, 
        Guid authorId, 
        string title, 
        string content, 
        DateTime expiresAt,
        string? description = null)
    {
        var now = DateTime.UtcNow;

        Id = Guid.CreateVersion7();
        CreatedAt = now;
        UpdatedAt = now;

        DocumentId = documentId;
        BaseVersionId = baseVersionId;
        AuthorId = authorId;

        Title = title;
        Content = content;
        Description = description;
        ExpiresAt = expiresAt;

        Status = ProposalStatus.Open;
    }

    public static Result<Proposal> Create(
        Guid documentId,
        Guid baseVersionId,
        Guid authorId,
        string title,
        string content,
        DateTime expiresAt,
        IReadOnlyList<Guid> voterIds,
        string? description = null)
    {
        if (string.IsNullOrEmpty(title) || string.IsNullOrWhiteSpace(title) || title.Trim().Length < Constants.DocumentVersionTitleMinLength)
            return Result.Failure<Proposal>(ProposalError.TitleTooShort());
        title = title.Trim();

        if (title.Length > Constants.DocumentVersionTitleMaxLength)
            return Result.Failure<Proposal>(ProposalError.TitleTooLong());

        if (content.Length > Constants.DocumentVersionContentMaxLength)
            return Result.Failure<Proposal>(ProposalError.ContentTooLong());

        if (expiresAt < DateTime.UtcNow)
            return Result.Failure<Proposal>(ProposalError.InvalidExpiresAt());

        var voters = voterIds.Distinct().ToList();
        if (voters.Count == 0)
            return Result.Failure<Proposal>(ProposalError.NoVoters());

        var proposal = new Proposal(documentId, baseVersionId, authorId, title, content, expiresAt, description);

        foreach (var voterId in voters)
            proposal._votes.Add(ProposalVote.Create(proposal.Id, voterId));

        var authorVote = proposal._votes.FirstOrDefault(v => v.UserId == authorId);
        if (authorVote != null)
        {
            authorVote.Decide(VoteDecision.Approve, null);
            proposal.CloseIfUnanimous();
        }

        return proposal;
    }

    public Result Vote(Guid userId, VoteDecision decision, string? comment = null)
    {
        if (!IsOpen)
            return Result.Failure(ProposalError.NotOpen());

        if (ExpiresAt < DateTime.UtcNow)
            return Result.Failure(ProposalError.Expired());

        var vote = _votes.FirstOrDefault(v => v.UserId == userId);
        if (vote == null)
            return Result.Failure(ProposalError.NoVoter());

        var result = vote.Decide(decision, comment);
        if (result.IsFailure)
            return result;

        if (decision == VoteDecision.Reject)
            Close(ProposalStatus.Rejected);
        else
            CloseIfUnanimous();

        UpdatedAt = DateTime.UtcNow;

        return Result.Success();
    }

    public Result Withdraw(Guid userId)
    {
        if (userId != AuthorId)
            return Result.Failure(ProposalError.NotAuthor());
        if (!IsOpen)
            return Result.Failure(ProposalError.NotOpen());

        Close(ProposalStatus.Withdrawn);
        return Result.Success();
    }

    public void Expire()
    {
        if (IsOpen && DateTime.UtcNow > ExpiresAt)
            Close(ProposalStatus.Expired);
    }

    public void MarkOutdated()
    {
        if (IsOpen)
            Close(ProposalStatus.Outdated);
    }

    public Result RemoveVoter(Guid userId)
    {
        if (!IsOpen)
            return Result.Failure(ProposalError.NotOpen());

        var vote = _votes.FirstOrDefault(v => v.UserId == userId);
        if (vote == null)
            return Result.Failure(ProposalError.NoVoter());

        if (vote.Decision != VoteDecision.Pending)
            return Result.Failure(ProposalError.AlreadyVoted());

        _votes.Remove(vote);
        if (_votes.Count == 0)
            Close(ProposalStatus.Expired);
        else
            CloseIfUnanimous();

        return Result.Success();
    }

    private void CloseIfUnanimous()
    {
        if (_votes.Count > 0 && _votes.All(v => v.Decision == VoteDecision.Approve))
            Close(ProposalStatus.Approved);
    }

    private void Close(ProposalStatus status)
    {
        Status = status;
        ClosedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }
}
