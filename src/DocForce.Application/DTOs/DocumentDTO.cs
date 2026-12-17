namespace DocForce.Application.DTOs;

#region CommandDTO
public record DocumentCreateRequest(
    string Slug,
    string Title,
    string Content);
#endregion

#region QueryDTO

public sealed record DocumentListItemDTO(
    Guid Id,
    string Slug,
    string Title,
    int Version,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    UserRefDTO Owner,
    UserRefDTO UpdatedBy,
    int OpenProposalsCount);

public sealed record DocumentDetailDTO(
    Guid Id,
    Guid CommunityId,
    string Slug,
    DateTime CreatedAt,
    UserRefDTO Owner,
    DocumentCurrentVersionDTO CurrentVersion,
    int OpenProposalsCount,
    DocumentPermissionsDTO Permissions);

public sealed record DocumentCurrentVersionDTO(
    Guid Id,
    int Version,
    string Title,
    string Content,
    DateTime CreatedAt,
    UserRefDTO Author);

public sealed record DocumentPermissionsDTO(
    bool CanPropose,
    bool CanDelete);

public sealed record VersionTimelineDTO(
    Guid CurrentVersionId,
    IReadOnlyList<VersionListItemDTO> Items);

public sealed record VersionListItemDTO(
    Guid Id,
    int Version,
    string Title,
    DateTime CreatedAt,
    UserRefDTO Author,
    ProposalRefDTO? Proposal,
    bool IsCurrent);


public sealed record VersionDetailDTO(
    Guid Id,
    int Version,
    string Title,
    string Content,
    DateTime CreatedAt,
    UserRefDTO Author,
    ProposalRefDTO? Proposal,
    int? PreviousVersion,
    bool IsCurrent);

#endregion