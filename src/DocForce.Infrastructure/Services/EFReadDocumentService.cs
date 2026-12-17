using DocForce.Application.DTOs;
using DocForce.Application.Interfaces.Services;
using DocForce.Domain.Permissions;
using DocForce.Domain.Proposals;
using DocForce.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace DocForce.Infrastructure.Services;

public class EFReadDocumentService(ApplicationContext context) : IReadDocumentService
{
    private readonly ApplicationContext _context = context;

    public async Task<VersionTimelineDTO?> GetAllVersionsFromDocument(Guid documentId, CancellationToken cancellationToken = default)
    {
        var currentVersionId = await _context.Documents
            .AsNoTracking()
            .Where(d => d.Id == documentId && d.DeletedAt == null)
            .Select(d => d.CurrentVersionId)
            .FirstOrDefaultAsync(cancellationToken);

        if (currentVersionId == null)
            return null;

        var currentId = currentVersionId.Value;

        var items = await _context.VersionDocuments
            .AsNoTracking()
            .Where(v => v.DocumentId == documentId)
            .Join(_context.Users,
                v => v.AuthorId,
                u => u.Id,
                (v, u) => new { Author = u, VersionDocument = v})
            .OrderBy(x => x.VersionDocument.Version)
            .Select(x => new VersionListItemDTO(
                x.VersionDocument.Id,
                x.VersionDocument.Version,
                x.VersionDocument.Title,
                x.VersionDocument.CreatedAt,
                new UserRefDTO(x.Author.Id, x.Author.Username),
                _context.Proposals
                    .Where(p => p.Id == x.VersionDocument.ProposalId)
                    .Select(p => new ProposalRefDTO(p.Id, p.Title, p.Description))
                    .FirstOrDefault(),
                x.VersionDocument.Id == currentVersionId))
            .Take(500)
            .ToListAsync(cancellationToken);

        return new VersionTimelineDTO(
            currentVersionId.Value,
            items);
    }

    public async Task<DocumentDetailDTO?> GetDocumentById(Guid id, Guid userId, CancellationToken cancellationToken = default)
    {
        return await _context.Documents
            .AsNoTracking()
            .Where(d => d.Id == id && d.DeletedAt == null)
            .Join(_context.Members.Where(m => m.LeftAt == null),
                d => new { d.CommunityId, UserId = userId },
                m => new { m.CommunityId, m.UserId },
                (d, m) => new { Document = d, Member = m})
            .Join(_context.Users,
                x => x.Document.OwnerId,
                u => u.Id,
                (x, u) => new { x.Document, x.Member, Owner = u })
            .Join(_context.VersionDocuments,
                x => x.Document.CurrentVersionId,
                vd => vd.Id,
                (x, vd) => new { x.Document, x.Member, x.Owner, VersionDocument = vd })
            .Join(_context.Users,
                x => x.VersionDocument.AuthorId,
                u => u.Id,
                (x, u) => new DocumentDetailDTO(
                    x.Document.Id, x.Document.CommunityId, x.Document.Slug, x.Document.CreatedAt,
                    new UserRefDTO(x.Owner.Id, x.Owner.Username),
                    new DocumentCurrentVersionDTO(
                        x.VersionDocument.Id, x.VersionDocument.Version, x.VersionDocument.Title,
                        x.VersionDocument.Content, x.VersionDocument.CreatedAt,
                        new UserRefDTO(u.Id, u.Username)),
                    _context.Proposals.Count(p => p.DocumentId == x.Document.Id && p.Status == ProposalStatus.Open),
                    new DocumentPermissionsDTO(
                        _context.PermissionRoles.Any(pr =>
                            pr.RoleId == x.Member.RoleId && pr.PermissionId == Permission.ProposalCreateId),
                        _context.PermissionRoles.Any(pr =>
                            pr.RoleId == x.Member.RoleId && pr.PermissionId == Permission.DocumentDeleteId))))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<DocumentDetailDTO?> GetDocumentBySlugInCommunity(string slug, Guid communityId, Guid userId, CancellationToken cancellationToken = default)
    {
        return await _context.Documents
            .AsNoTracking()
            .Where(d => d.Slug == slug && d.CommunityId == communityId && d.DeletedAt == null)
            .Join(_context.Members.Where(m => m.LeftAt == null),
                d => new { d.CommunityId, UserId = userId },
                m => new { m.CommunityId, m.UserId },
                (d, m) => new { Document = d, Member = m})
            .Join(_context.Users,
                x => x.Document.OwnerId,
                u => u.Id,
                (x, u) => new { x.Document, x.Member, Owner = u })
            .Join(_context.VersionDocuments,
                x => x.Document.CurrentVersionId,
                vd => vd.Id,
                (x, vd) => new { x.Document, x.Member, x.Owner, VersionDocument = vd})
            .Join(_context.Users,
                x => x.VersionDocument.AuthorId,
                u => u.Id,
                (x, u) => new DocumentDetailDTO(
                    x.Document.Id, x.Document.CommunityId, x.Document.Slug, x.Document.CreatedAt,
                    new UserRefDTO(x.Owner.Id, x.Owner.Username),
                    new DocumentCurrentVersionDTO(
                        x.VersionDocument.Id, x.VersionDocument.Version, x.VersionDocument.Title,
                        x.VersionDocument.Content, x.VersionDocument.CreatedAt,
                        new UserRefDTO(u.Id, u.Username)),
                    _context.Proposals.Count(p => p.DocumentId == x.Document.Id && p.Status == ProposalStatus.Open),
                    new DocumentPermissionsDTO(
                        _context.PermissionRoles.Any(pr =>
                            pr.RoleId == x.Member.RoleId && pr.PermissionId == Permission.ProposalCreateId),
                        _context.PermissionRoles.Any(pr =>
                            pr.RoleId == x.Member.RoleId && pr.PermissionId == Permission.DocumentDeleteId))))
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
                    x.Document.Id, x.Document.Slug, x.VersionDocument.Title, x.Document.CurrentVersionNumber,
                    x.Document.CreatedAt, x.VersionDocument.CreatedAt,
                    new UserRefDTO(x.Owner.Id, x.Owner.Username),
                    new UserRefDTO(u.Id, u.Username),
                    _context.Proposals.Count(
                        p => p.DocumentId == x.Document.Id && p.Status == ProposalStatus.Open)));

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

    public async Task<VersionDetailDTO?> GetVersionDocumentCheckpointDetail(Guid documentId, int version, CancellationToken cancellationToken = default)
    {
        return await _context.VersionDocuments
            .AsNoTracking()
            .Where(v => v.DocumentId == documentId && v.Version == version)
            .Join(_context.Users,
                v => v.AuthorId,
                u => u.Id,
                (v, u) => new { VersionDocument = v, Author = u })
            .Join(_context.Documents,
                x => x.VersionDocument.DocumentId,
                d => d.Id,
                (x, d) => new { x.VersionDocument, x.Author, Document = d })
            .Select(x => new VersionDetailDTO(
                x.VersionDocument.Id,
                x.VersionDocument.Version,
                x.VersionDocument.Title,
                x.VersionDocument.Content,
                x.VersionDocument.CreatedAt,
                new UserRefDTO(x.Author.Id, x.Author.Username),
                _context.Proposals
                    .Where(p => p.Id == x.VersionDocument.ProposalId)
                    .Select(p => new ProposalRefDTO(p.Id, p.Title, p.Description))
                    .FirstOrDefault(),
                _context.VersionDocuments
                    .Where(v => v.Id == x.VersionDocument.ParentVersionId)
                    .Select(v => (int?)v.Version)
                    .FirstOrDefault(),
                x.VersionDocument.Id == x.Document.CurrentVersionId))
            .FirstOrDefaultAsync(cancellationToken);
    }
}
