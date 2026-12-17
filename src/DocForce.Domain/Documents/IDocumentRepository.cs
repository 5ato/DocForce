namespace DocForce.Domain.Documents;

public interface IDocumentRepository
{
    Task<bool> ExistById(Guid id, CancellationToken cancellationToken = default);
    Task<bool> ExistVersionByDocumentId(Guid documentId, int version, CancellationToken cancellationToken = default);
    Task<bool> ExistVersionById(Guid id, CancellationToken cancellationToken = default);
    Task<Document?> GetDocumentById(Guid id, CancellationToken cancellationToken = default);
    Task<Guid?> GetCommunityIdByDocumentId(Guid documentId, CancellationToken cancellationToken = default);
    Task<VersionDocument?> GetVersionDocumntById(Guid id, CancellationToken cancellationToken = default);
    Task<bool> SlugExistInCommunity(string slug, Guid communityId, CancellationToken cancellationToken = default);
    Task AddAsync(Document document, CancellationToken cancellationToken = default);
    Task AddVersionAsync(VersionDocument version, CancellationToken cancellationToken = default);
}
