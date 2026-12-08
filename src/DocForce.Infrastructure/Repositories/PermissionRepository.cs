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

    public Task<bool> HasPermission(Guid userId, Guid communityId, string permissionName, CancellationToken cancellationToken = default)
    {
        return _context.Database.SqlQueryRaw<bool>("""
            SELECT EXISTS(
                SELECT 1 FROM "Members" m
                INNER JOIN "MemberRoles" as mr ON m."Id" = mr."MemberId"
                INNER JOIN "PermissionRoles" as pr ON mr."RoleId" = pr."RoleId"
                INNER JOIN "Permissions" as p ON pr."PermissionId" = p."Id"
                WHERE m."UserId" = {0} AND m."CommunityId" = {1} AND p."Name" = {2}
            )
            """,
            userId, communityId, permissionName)
            .SingleAsync(cancellationToken);
    }
}
