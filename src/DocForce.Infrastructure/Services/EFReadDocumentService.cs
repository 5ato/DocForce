using DocForce.Application.DTOs.Common;
using DocForce.Application.DTOs.Document;
using DocForce.Application.DTOs.Proposal;
using DocForce.Application.DTOs.User;
using DocForce.Application.Interfaces.Services;
using DocForce.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace DocForce.Infrastructure.Services;

public class EFReadDocumentService(ApplicationContext context) : IReadDocumentService
{
    private readonly ApplicationContext _context = context;

    public async Task<VersionDocumentTimelineDTO> GetAllVersionsFromDocument(Guid documentId, CancellationToken cancellationToken = default)
    {
        var currentVersionId = await _context.Documents
            .Where(d => d.Id == documentId)
            .Select(d => d.CurrentVersionId)
            .FirstAsync(cancellationToken);

        var items = await _context.VersionDocuments
            .AsNoTracking()
            .Where(v => v.DocumentId == documentId)
            .OrderBy(v => v.Version)
            .Select(v => new VersionDocumentCheckpointDTO(
                v.Id,
                v.Version,
                v.Title,
                v.CreatedAt,
                _context.Users
                    .Where(u => u.Id == v.AuthorId)
                    .Select(u => new UserDTO(u.Id, u.Username, u.CreatedAt))
                    .First(),
                _context.Proposals
                    .Where(p => p.Id == v.ProposalId)
                    .Select(p => new ProposalDTO(p.Id, p.Description, p.ClosedAt))
                    .FirstOrDefault(),
                v.Id == currentVersionId))
            .Take(500)
            .ToListAsync(cancellationToken);

        return new VersionDocumentTimelineDTO(
            currentVersionId!.Value,
            items);
    }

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
                        new UserDTO(u.Id, u.Username, u.CreatedAt)),
                    _context.Proposals.Count(p => p.DocumentId == x.Document.Id && p.Status == Domain.Proposals.ProposalStatus.Open)))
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
                        new UserDTO(u.Id, u.Username, u.CreatedAt)),
                    _context.Proposals.Count(p => p.DocumentId == x.Document.Id && p.Status == Domain.Proposals.ProposalStatus.Open)))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<PagedResult<DocumentListItemDTO>> GetDocuments(Guid communityId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = _context.Documents
            .AsNoTracking()
            .Where(d => d.CommunityId == communityId && d.DeletedAt == null)
            .OrderBy(d => d.CreatedAt)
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

    public async Task<VersionDocumentCheckpointDetailDTO> GetVersionDocumentCheckpointDetail(Guid documentId, int version, CancellationToken cancellationToken = default)
    {
        var currentVersionId = await _context.Documents
            .Where(d => d.Id == documentId)
            .Select(d => d.CurrentVersionId)
            .FirstAsync(cancellationToken);

        return await _context.VersionDocuments
            .AsNoTracking()
            .Where(v => v.DocumentId == documentId)
            .OrderBy(v => v.Version)
            .Select(v => new VersionDocumentCheckpointDetailDTO(
                v.Id,
                v.Version,
                v.Title,
                v.Content,
                v.CreatedAt,
                _context.Users
                    .Where(u => u.Id == v.AuthorId)
                    .Select(u => new UserDTO(u.Id, u.Username, u.CreatedAt))
                    .First(),
                _context.Proposals
                    .Where(p => p.Id == v.ProposalId)
                    .Select(p => new ProposalDTO(p.Id, p.Description, p.ClosedAt))
                    .FirstOrDefault(),
                v.Id == currentVersionId))
            .FirstAsync(cancellationToken);
    }
}
