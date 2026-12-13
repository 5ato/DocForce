using DocForce.Domain.Common;
using DocForce.Share;

namespace DocForce.Domain.Proposals;

public class ProposalError : BaseError
{
    public ProposalError(string code, string description, ErrorType errorType) : base(code, description, errorType)
    {
    }

    public static ProposalError TitleTooLong() => new(
        "Proposal.Title",
        $"The Title cannot be longer than {Constants.DocumentVersionTitleMaxLength} characters",
        ErrorType.BadRequest);

    public static ProposalError TitleTooShort() => new(
        "Proposal.Title",
        $"The Title cannot be shorter than {Constants.DocumentVersionTitleMinLength} characters",
        ErrorType.BadRequest);

    public static ProposalError ContentTooLong() => new(
        "Proposal.Content",
        $"The Content cannot be longer than {Constants.DocumentVersionContentMaxLength} characters",
        ErrorType.BadRequest);

    public static ProposalError InvalidExpiresAt() => new(
        "Proposal.ExpiresAt",
        $"Invalid value ExpiresAt",
        ErrorType.BadRequest);

    public static ProposalError NoVoters() => new(
        "Proposal.Vote",
        $"No one in community can vote for this proposal",
        ErrorType.BadRequest);

    public static ProposalError AlreadyVoted() => new(
        "Proposal.Already",
        $"This member already voted",
        ErrorType.BadRequest);

    public static ProposalError InvalidDecision() => new(
        "Proposal.Decision",
        $"Invalid value for decision",
        ErrorType.BadRequest);

    public static ProposalError NotOpen() => new(
        "Proposal.NotOpen",
        $"Proposal not open",
        ErrorType.BadRequest);

    public static ProposalError Expired() => new(
        "Proposal.Expired",
        $"Proposal Expired",
        ErrorType.BadRequest);

    public static ProposalError NoVoter() => new(
        "Proposal.Voter",
        $"This voter not exists",
        ErrorType.BadRequest);

    public static ProposalError NotAuthor() => new(
        "Proposal.NoAuthor",
        $"This member is not author for this proposal",
        ErrorType.Unauthorized);

    public static ProposalError NoChanges() => new(
        "Proposal.NoChanges",
        $"This proposal have no changes",
        ErrorType.BadRequest);
}
