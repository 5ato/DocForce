using DocForce.Domain.Documents;
using DocForce.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace DocForce.Infrastructure.Repositories;

public class DocumentRepository(ApplicationContext context) : IDocumentRepository
{
    private readonly ApplicationContext _context = context;

    public async Task AddAsync(Document document, CancellationToken cancellationToken = default)
    {
        await _context.Documents.AddAsync(document, cancellationToken);
    }

    public async Task AddVersionAsync(VersionDocument version, CancellationToken cancellationToken = default)
    {
        await _context.VersionDocuments.AddAsync(version, cancellationToken);
    }

    public async Task<bool> ExistById(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Documents.AnyAsync(d => d.Id == id && d.DeletedAt == null, cancellationToken);
    }

    public async Task<bool> ExistVersionByDocumentId(Guid documentId, int version, CancellationToken cancellationToken = default)
    {
        return await _context.VersionDocuments.AnyAsync(vd => vd.DocumentId == documentId && vd.Version == version, cancellationToken);
    }

    public async Task<bool> ExistVersionById(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.VersionDocuments.AnyAsync(vd => vd.Id == id, cancellationToken);
    }

    public async Task<Document?> GetDocumentById(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Documents.FirstOrDefaultAsync(d => d.Id == id && d.DeletedAt == null, cancellationToken);
    }

    public async Task<Guid?> GetCommunityIdByDocumentId(Guid documentId, CancellationToken cancellationToken = default)
    {
        return await _context.Documents
            .AsNoTracking()
            .Where(d => d.Id == documentId && d.DeletedAt == null)
            .Select(d => (Guid?)d.CommunityId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<VersionDocument?> GetVersionDocumntById(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.VersionDocuments.FirstOrDefaultAsync(vd => vd.Id == id, cancellationToken);
    }

    public async Task<bool> SlugExistInCommunity(string slug, Guid communityId, CancellationToken cancellationToken = default)
    {
        return await _context.Documents.AnyAsync(d => d.Slug == slug && d.CommunityId == communityId, cancellationToken);
    }
}
