using DocForce.Application.DTOs.Community;
using DocForce.Application.DTOs.Document;
using DocForce.Application.DTOs.User;
using DocForce.Domain.Proposals;

namespace DocForce.Application.DTOs.Proposal;

public record ProposalDTO(
    Guid Id,
    string? Description,
    DateTime? ClosedAt);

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
    Guid ProposalId,
    string Title,
    string? Description,
    DateTime? ClosedAt,
    ProposalStatus Status,
    UserDTO Author,
    DateTime CreatedAt,
    DateTime ExpiresAt,
    Guid BaseVersionId,
    VoteTallyDTO Tally,
    VoteDecision MyVote);

public record ProposalDetailDTO(
    Guid ProposalId,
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

public record MyProposalDetailListItemDTO(
    Guid ProposalId,
    string Title,
    string? Description,
    ProposalStatus Status,
    DocumentDTO Document,
    CommunityDTO Community,
    DateTime CreatedAt,
    DateTime ExpiresAt,
    DateTime? ClosedAt,
    VoteTallyDTO Tally);

public record VoteTallyDTO(
    int Approved, int Pending, int Rejected);

public record WaitingVoteDetailListItemDTO(
    Guid VoteId,
    Guid ProposalId,
    string Title,
    string? Description,
    UserDTO Author,
    DocumentDTO Document,
    CommunityDTO Community,
    DateTime CreatedAt,
    DateTime ExpiresAt,
    VoteTallyDTO Tally);
