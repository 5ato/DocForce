using DocForce.Application.DTOs.User;
using DocForce.Domain.Proposals;

namespace DocForce.Application.DTOs.Proposal;

public record CreateProposalRequest(
    Guid BaseVersionId,
    string Title,
    string Content,
    DateTime ExpiresAt,
    string? Description);

public record CastVoteRequest(
    VoteDecision Decision,
    string? Comment);

public record RollbackVersionDocumentRequest(
    Guid TargetVersionId,
    DateTime ExpiresAt,
    string? Description);

public record ProposalListItemDTO(
    Guid Id,
    string Title,
    string? Description,
    DateTime? ClosedAt,
    ProposalStatus Status,
    UserDTO Author,
    DateTime CreatedAt,
    DateTime ExpiresAt,
    Guid BaseVersionId,
    VoteTallyDTO Tally);

public record ProposalDetailDTO(
    Guid Id,
    string Title,
    string Content,
    string? Description,
    DateTime? ClosedAt,
    ProposalStatus Status,
    UserDTO Author,
    DateTime CreatedAt,
    DateTime ExpiresAt,
    Guid BaseVersionId,
    VoteTallyDTO Tally);

public record VoteTallyDTO(
    int Approved, int Pending, int Rejected);
