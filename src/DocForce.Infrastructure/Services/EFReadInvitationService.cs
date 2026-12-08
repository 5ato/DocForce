using DocForce.Application.DTOs.Common;
using DocForce.Application.DTOs.Community;
using DocForce.Application.DTOs.Invitation;
using DocForce.Application.DTOs.User;
using DocForce.Application.Interfaces.Services;
using DocForce.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace DocForce.Infrastructure.Services;

public class EFReadInvitationService(ApplicationContext context) : IReadInvitationService
{
    private readonly ApplicationContext _context = context;

    public async Task<DetailInvitationDTO?> GetDetailInvitation(Guid id, CancellationToken cancellationToken = default)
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
                (x, u) => new DetailInvitationDTO(
                    x.Invitation.Id,
                    new CommunityDTO(x.Community.Id, x.Community.Name, x.Community.OwnerId),
                    new RoleDTO(x.Role.Id, x.Role.CommunityId, x.Role.Name),
                    x.Invitation.ExpiresAt,
                    x.Invitation.MaxUses,
                    x.Invitation.UsedCount,
                    x.Invitation.CreatedAt,
                    new UserDTO(u.Id, u.Username, u.CreatedAt)))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<PagedResult<InvitationDTO>> GetInvitationsInCommunity(Guid communityId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = _context.Invitations
            .AsNoTracking()
            .Where(i => i.CommunityId == communityId 
                && i.RevokedAt == null 
                && (i.MaxUses == null || i.UsedCount < i.MaxUses) 
                && i.ExpiresAt > DateTime.UtcNow)
            .Select(i => new InvitationDTO(
                i.Id,
                i.CommunityId,
                i.RoleId,
                i.ExpiresAt,
                i.MaxUses,
                i.UsedCount,
                i.CreatedAt,
                i.CreatedBy));

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(i => i.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        
        return new PagedResult<InvitationDTO>()
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = page,
            PageSize = pageSize
        };
    }
}
