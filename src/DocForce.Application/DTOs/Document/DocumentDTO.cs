using DocForce.Application.DTOs.Permission;
using DocForce.Application.DTOs.Proposal;
using DocForce.Application.DTOs.User;

namespace DocForce.Application.DTOs.Document;

public record DocumentDTO(
    Guid Id,
    Guid OwnerId,
    Guid CommunityId,
    string Slug,
    Guid? CurrentVersionId,
    int CurrentVersionNumber);

public record DocumentCreateRequest(
    string Slug,
    string Title,
    string Content);

public record DocumentDetailDTO(
    Guid Id,
    string Slug,
    Guid CommunityId,
    DateTime CreatedAt,
    UserDTO Owner,
    VersionDocumentDetailDTO CurrentVersion,
    int OpenProposalsCount);

public record DocumentDetailUserView(
    DocumentDetailDTO Document,
    IList<PermissionDTO> Permissions);

public record VersionDocumentDetailDTO(
    Guid Id,
    int Version,
    string Title,
    string Content,
    DateTime CreatedAt,
    UserDTO Author);

public record VersionDocumentTimelineDTO(
    Guid CurrentVersionId,
    IList<VersionDocumentCheckpointDTO> Items);

public record VersionDocumentCheckpointDTO(
    Guid Id,
    int Version,
    string Title,
    DateTime CreatedAt,
    UserDTO Author,
    ProposalDTO? Proposal,
    bool IsCurrent);

public record VersionDocumentCheckpointDetailDTO(
    Guid Id,
    int Version,
    string Title,
    string Content,
    DateTime CreatedAt,
    UserDTO Author,
    ProposalDTO? Proposal,
    bool IsCurrent);

public record DocumentListItemDTO(
    Guid Id,
    Guid OwnerId,
    Guid CommunityId,
    string Slug,
    string Title,
    int Version,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    UserDTO Owner,
    UserDTO UpdatedBy);
