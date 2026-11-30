using DocForce.Application.Interfaces.Repositories;
using DocForce.Domain.Entities;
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
            .ToListAsync();
    }

    public async Task<IList<Permission>> GetDefaultPermissions(CancellationToken cancellationToken = default)
    {
        return await GetByNames([.. Permission.DefaultPermissions], cancellationToken);
    }

    public Task<bool> HasPermission(Guid userId, Guid communityId, string permissionName, CancellationToken cancellationToken = default)
    {
        return _context.Members
            .Where(m => m.UserId == userId && m.CommunityId == communityId)
            .SelectMany(m => m.MemberRoles)
            .Select(mr => mr.Role!)
            .Where(r => r.CommunityId == communityId)
            .SelectMany(r => r.PermissionRoles)
            .Select(pr => pr.Permission!)
            .AnyAsync(p => p.Name == permissionName, cancellationToken);
    }
}
