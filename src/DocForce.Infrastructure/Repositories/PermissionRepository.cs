using DocForce.Domain.Communities;
using DocForce.Domain.Permissions;
using DocForce.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace DocForce.Infrastructure.Repositories;

public class PermissionRepository : IPermissionRepository
{
    private readonly ApplicationContext _context;

    public PermissionRepository(ApplicationContext context)
    {
        _context = context;
    }

    public async Task<IList<Permission>> GetByNames(IList<string> names, CancellationToken cancellationToken = default)
    {
        return await _context.Permissions
            .Where(p => names.Contains(p.Name))
            .ToListAsync(cancellationToken);
    }

    public async Task<IList<Permission>> GetDefaultPermissions(CancellationToken cancellationToken = default)
    {
        return await GetByNames([.. Permission.DefaultPermissions], cancellationToken);
    }

    public async Task<bool> HasCommunityPermission(Guid userId, Guid communityId, string permissionName, CancellationToken cancellationToken = default)
    {
        return await _context.Members
            .AsNoTracking()
            .Where(m => m.UserId == userId && m.CommunityId == communityId && m.LeftAt == null)
            .Join(_context.PermissionRoles,
                m => m.RoleId,
                pr => pr.RoleId,
                (m, pr) => new { Member = m, PermissionRole = pr })
            .Join(_context.Permissions,
                x => x.PermissionRole.PermissionId,
                p => p.Id,
                (x, p) => new { x.Member, x.PermissionRole, Permision = p })
            .Where(x => x.Permision.Name == permissionName)
            .AnyAsync(cancellationToken);
    }

    public async Task<bool> HasDocumentPermission(Guid userId, Guid documentId, string permissionName, CancellationToken cancellationToken = default)
    {
        return await _context.Documents
            .AsNoTracking()
            .Where(d => d.Id == documentId && d.DeletedAt == null)
            .Join(_context.Members,
                d => new { d.CommunityId, UserId = userId },
                m => new { m.CommunityId, m.UserId },
                (d, m) => new { Document = d, Member = m})
            .Where(x => x.Member.LeftAt == null)
            .Join(_context.PermissionRoles,
                x => x.Member.RoleId,
                pr => pr.RoleId,
                (x, pr) => new { x.Member, PermissionRole = pr })
            .Join(_context.Permissions,
                x => x.PermissionRole.PermissionId,
                p => p.Id,
                (x, p) => new { x.Member, x.PermissionRole, Permision = p })
            .Where(x => x.Permision.Name == permissionName)
            .AnyAsync(cancellationToken);
    }
}
