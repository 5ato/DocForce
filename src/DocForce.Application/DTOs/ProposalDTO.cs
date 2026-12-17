using DocForce.Domain.Proposals;

namespace DocForce.Application.DTOs;

#region CommandDTO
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
#endregion

#region QueryDTO

public sealed record ProposalListItemDTO(
    Guid Id,
    string Title,
    string? Description,
    ProposalStatus Status,
    UserRefDTO Author,
    DateTime CreatedAt,
    DateTime ExpiresAt,
    DateTime? ClosedAt,
    int BaseVersion,
    bool IsBaseOutdated,
    VoteTallyDTO Tally,
    VoteDecision? MyVote);

public sealed record ProposalDetailDTO(
    Guid Id,
    ProposalStatus Status,
    string Title,
    string? Description,
    UserRefDTO Author,
    DocumentRefDTO Document,
    ProposalBaseVersionDTO BaseVersion,
    int CurrentVersionNumber,
    bool IsBaseOutdated,
    string Content,
    VersionRefDTO? ResultingVersion,
    DateTime CreatedAt,
    DateTime ExpiresAt,
    DateTime? ClosedAt,
    VoteTallyDTO Tally,
    IReadOnlyList<ProposalVoteDTO> Votes,
    VoteDecision? MyVote,
    ProposalPermissionsDTO Permissions);

public sealed record ProposalBaseVersionDTO(
    Guid Id,
    int Version,
    string Title,
    string Content);

public sealed record ProposalVoteDTO(
    UserRefDTO User,
    VoteDecision Decision,
    string? Comment,
    DateTime? DecidedAt);

public sealed record ProposalPermissionsDTO(
    bool CanVote,
    bool CanWithdraw,
    bool CanRemoveVoters);

public sealed record PendingVoteListItemDTO(
    Guid ProposalId,
    string Title,
    string? Description,
    UserRefDTO Author,
    DocumentRefDTO Document,
    CommunityRefDTO Community,
    DateTime CreatedAt,
    DateTime ExpiresAt,
    bool IsBaseOutdated,
    VoteTallyDTO Tally);

public sealed record PendingVoteCountDTO(int Count);

public sealed record MyProposalListItemDTO(
    Guid Id,
    string Title,
    string? Description,
    ProposalStatus Status,
    DocumentRefDTO Document,
    CommunityRefDTO Community,
    DateTime CreatedAt,
    DateTime ExpiresAt,
    DateTime? ClosedAt,
    VoteTallyDTO Tally,
    VersionRefDTO? ResultingVersion);
#endregion