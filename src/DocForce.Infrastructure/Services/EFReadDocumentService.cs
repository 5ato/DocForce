using DocForce.Application.DTOs.Common;
using DocForce.Application.DTOs.Document;
using DocForce.Application.DTOs.User;
using DocForce.Application.Interfaces.Services;
using DocForce.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace DocForce.Infrastructure.Services;

public class EFReadDocumentService(ApplicationContext context) : IReadDocumentService
{
    private readonly ApplicationContext _context = context;

    public async Task<DocumentDetailDTO?> GetDocumentById(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Documents
            .AsNoTracking()
            .Where(d => d.Id == id && d.DeletedAt == null)
            .Join(_context.Users,
                d => d.OwnerId,
                u => u.Id,
                (d, u) => new { Document = d, Owner = u })
            .Join(_context.VersionDocuments,
                x => x.Document.CurrentVersionId,
                vd => vd.Id,
                (x, vd) => new { x.Document, x.Owner, VersionDocument = vd })
            .Join(_context.Users,
                x => x.VersionDocument.AuthorId,
                u => u.Id,
                (x, u) => new DocumentDetailDTO(
                    x.Document.Id, x.Document.Slug, x.Document.CommunityId, x.Document.CreatedAt,
                    new UserDTO(x.Owner.Id, x.Owner.Username, x.Owner.CreatedAt),
                    new VersionDocumentDetailDTO(
                        x.VersionDocument.Id, x.VersionDocument.Version, x.VersionDocument.Title,
                        x.VersionDocument.Content, x.VersionDocument.CreatedAt,
                        new UserDTO(u.Id, u.Username, u.CreatedAt))))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<DocumentDetailDTO?> GetDocumentBySlugInCommunity(string slug, Guid communityId, CancellationToken cancellationToken = default)
    {
        return await _context.Documents
            .AsNoTracking()
            .Where(d => d.Slug == slug && d.CommunityId == communityId && d.DeletedAt == null)
            .Join(_context.Users,
                d => d.OwnerId,
                u => u.Id,
                (d, u) => new { Document = d, Owner = u })
            .Join(_context.VersionDocuments,
                x => x.Document.CurrentVersionId,
                vd => vd.Id,
                (x, vd) => new { x.Document, x.Owner, VersionDocument = vd})
            .Join(_context.Users,
                x => x.VersionDocument.AuthorId,
                u => u.Id,
                (x, u) => new DocumentDetailDTO(
                    x.Document.Id, x.Document.Slug, x.Document.CommunityId, x.Document.CreatedAt,
                    new UserDTO(x.Owner.Id, x.Owner.Username, x.Owner.CreatedAt),
                    new VersionDocumentDetailDTO(
                        x.VersionDocument.Id, x.VersionDocument.Version, x.VersionDocument.Title,
                        x.VersionDocument.Content, x.VersionDocument.CreatedAt,
                        new UserDTO(u.Id, u.Username, u.CreatedAt))))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<PagedResult<DocumentListItemDTO>> GetDocuments(Guid communityId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = _context.Documents
            .AsNoTracking()
            .Where(d => d.CommunityId == communityId && d.DeletedAt == null)
            .Join(_context.Users,
                d => d.OwnerId,
                u => u.Id,
                (d, u) => new { Document = d, Owner = u })
            .Join(_context.VersionDocuments,
                x => x.Document.CurrentVersionId,
                vd => vd.Id,
                (x, vd) => new { x.Document, VersionDocument = vd, x.Owner})
            .Join(_context.Users,
                x => x.VersionDocument.AuthorId,
                u => u.Id,
                (x, u) => new DocumentListItemDTO(
                    x.Document.Id,
                    x.Owner.Id, x.Document.CommunityId, x.Document.Slug,
                    x.VersionDocument.Title, x.VersionDocument.Version,
                    x.Document.CreatedAt, x.VersionDocument.CreatedAt,
                    new UserDTO(x.Owner.Id, x.Owner.Username, x.Owner.CreatedAt),
                    new UserDTO(u.Id, u.Username, u.CreatedAt)));

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(d => d.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<DocumentListItemDTO>()
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = page,
            PageSize = pageSize
        };
    }
}
