using DocForce.Application.DTOs;
using DocForce.Application.DTOs.Auth;
using DocForce.Application.Interfaces.Services;
using DocForce.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace DocForce.Infrastructure.Services;

public class EFReadInvitationService(ApplicationContext context) : IReadInvitationService
{
    private readonly ApplicationContext _context = context;

    public async Task<bool> ExistInvitation(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Invitations.AnyAsync(i => i.Id == id, cancellationToken);
    }

    public async Task<InvitationPreviewDTO?> GetDetailInvitation(Guid id, Guid userId, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        return await _context.Invitations
            .AsNoTracking()
            .Where(i => i.Id == id
                && i.RevokedAt == null
                && (i.MaxUses == null || i.UsedCount < i.MaxUses)
                && i.ExpiresAt > now)
            .Join(_context.Communities,
                i => i.CommunityId,
                c => c.Id,
                (i, c) => new { Invitation = i, Community = c })
            .Join(_context.Roles,
                x => x.Invitation.RoleId,
                r => r.Id,
                (x, r) => new { x.Invitation, x.Community, Role = r })
            .Join(_context.Users,
                x => x.Invitation.CreatedBy,
                u => u.Id,
                (x, u) => new { x.Invitation, x.Community, x.Role, CreatedBy = u })
            .Select(x => new InvitationPreviewDTO(
                x.Community.Id, x.Community.Name, x.Role.Name, x.Invitation.ExpiresAt,
                x.Community.Members.Any(m => m.UserId == userId && m.LeftAt == null)))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<PagedResult<InvitationListItemDTO>> GetInvitationsInCommunity(Guid communityId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = _context.Invitations
            .AsNoTracking()
            .Where(i => i.CommunityId == communityId 
                && i.RevokedAt == null 
                && (i.MaxUses == null || i.UsedCount < i.MaxUses) 
                && i.ExpiresAt > DateTime.UtcNow)
            .Join(_context.Roles,
                i => i.RoleId,
                r => r.Id,
                (i, r) => new { Invitation = i, Role = r})
            .Join(_context.Users,
                x => x.Invitation.CreatedBy,
                u => u.Id,
                (x, u) => new { x.Invitation, x.Role, CreatedBy = u })
            .OrderByDescending(x => x.Invitation.CreatedAt)
            .Select(x => new InvitationListItemDTO(
                x.Invitation.Id,
                new RoleRefDTO(x.Role.Id, x.Role.Name),
                new UserRefDTO(x.CreatedBy.Id, x.CreatedBy.Username),
                x.Invitation.CreatedAt,
                x.Invitation.ExpiresAt,
                x.Invitation.MaxUses,
                x.Invitation.UsedCount));

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        
        return new PagedResult<InvitationListItemDTO>()
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = page,
            PageSize = pageSize
        };
    }
}
