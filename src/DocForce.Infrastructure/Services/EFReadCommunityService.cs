using DocForce.Application.DTOs.Common;
using DocForce.Application.DTOs.Community;
using DocForce.Application.DTOs.Permission;
using DocForce.Application.Interfaces.Services;
using DocForce.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace DocForce.Infrastructure.Services;

public class EFReadCommunityService(ApplicationContext context) : IReadCommunityService
{
    private readonly ApplicationContext _context = context;

    public async Task<PagedResult<CommunityDTO>> GetAllByOwnerId(
        Guid ownerId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Communities
            .AsNoTracking()
            .Where(c => c.OwnerId == ownerId);

        var totalCount = await GetCountCommunityPerUser(ownerId, cancellationToken);

        var items = await query
            .OrderBy(c => c.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new CommunityDTO(
                c.Id,
                c.Name,
                c.OwnerId))
            .ToListAsync(cancellationToken);

        return new PagedResult<CommunityDTO>
        {
            Items = items,
            PageNumber = page,
            PageSize = pageSize,
            TotalCount = totalCount,
        };
    }

    public async Task<int> GetCountCommunityPerUser(Guid ownerId, CancellationToken cancellationToken = default)
    {
        return await _context.Communities.CountAsync(c => c.OwnerId == ownerId, cancellationToken);
    }

    public async Task<PagedResult<CommunitySearchListItem>> Search(
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Communities.AsNoTracking().AsQueryable();

        if (!string.IsNullOrEmpty(search))
        {
            var escapedName = EscapeLikePattern(search.Trim());
            query = query.Where(c => EF.Functions.ILike(c.Name, $"%{escapedName}%", "\\"));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(c => c.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new CommunitySearchListItem(
                c.Id,
                c.Name,
                c.OwnerId,
                c.Members.Count))
            .ToListAsync(cancellationToken);

        return new PagedResult<CommunitySearchListItem>
        {
            Items = items,
            PageNumber = page,
            PageSize = pageSize,
            TotalCount = totalCount,
        };
    }

    private static string EscapeLikePattern(string input) =>
        input
            .Replace("\\", "\\\\")
            .Replace("%", "\\%")
            .Replace("_", "\\_");

    public async Task<CommunityDTO?> GetById(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Communities
            .AsNoTracking()
            .Select(c => new CommunityDTO(c.Id, c.Name, c.OwnerId))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<PagedResult<MemberWithRolesDTO>> GetAllMembersWithRoleCommunity(Guid communityId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = _context.Members
            .AsNoTracking()
            .Where(m => m.CommunityId == communityId && m.LeftAt == null)
            .Select(m => new MemberWithRolesDTO(
                m.Id, m.UserId, m.CommunityId, m.CreatedAt,
                new RoleDTO(m.Role!.Id, m.Role.CommunityId, m.Role.Name)));

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(mwr => mwr.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<MemberWithRolesDTO>()
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = page,
            PageSize = pageSize
        };
    }

    public async Task<PagedResult<RoleWithPermissionsDTO>> GetAllRolesWithPermissions(Guid communityId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = _context.Roles
            .AsNoTracking()
            .Where(r => r.CommunityId == communityId)
            .Select(r => new RoleWithPermissionsDTO(
                r.Id,
                r.CommunityId,
                r.Name,
                r.PermissionRoles
                    .Join(_context.Permissions,
                        pr => pr.PermissionId,
                        p => p.Id,
                        (pr, p) => new PermissionDTO(p.Id, p.Name))
                    .ToList()));

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(rwp => rwp.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<RoleWithPermissionsDTO>()
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = page,
            PageSize = pageSize
        };
    }
}
