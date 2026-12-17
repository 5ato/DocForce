using DocForce.Application.DTOs;

namespace DocForce.Application.Interfaces.Services;

public interface IReadDocumentService
{
    Task<VersionTimelineDTO?> GetAllVersionsFromDocument(Guid documentId, CancellationToken cancellationToken = default);
    Task<VersionDetailDTO?> GetVersionDocumentCheckpointDetail(Guid documentId, int version, CancellationToken cancellationToken = default);
    Task<PagedResult<DocumentListItemDTO>> GetDocuments(Guid communityId, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<DocumentDetailDTO?> GetDocumentBySlugInCommunity(string slug, Guid communityId, Guid userId, CancellationToken cancellationToken = default);
    Task<DocumentDetailDTO?> GetDocumentById(Guid id, Guid userId, CancellationToken cancellationToken = default);
}
