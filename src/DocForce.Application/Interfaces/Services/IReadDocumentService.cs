using DocForce.Application.DTOs.Common;
using DocForce.Application.DTOs.Document;

namespace DocForce.Application.Interfaces.Services;

public interface IReadDocumentService
{
    Task<PagedResult<DocumentListItemDTO>> GetDocuments(Guid communityId, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<DocumentDetailDTO?> GetDocumentBySlugInCommunity(string slug, Guid communityId, CancellationToken cancellationToken = default);
    Task<DocumentDetailDTO?> GetDocumentById(Guid id, CancellationToken cancellationToken = default);
}
