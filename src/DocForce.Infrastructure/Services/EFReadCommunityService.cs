using DocForce.Application.DTOs;
using DocForce.Application.Interfaces.Services;
using DocForce.Domain.Communities;
using DocForce.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace DocForce.Infrastructure.Services;

public class EFReadCommunityService(ApplicationContext context) : IReadCommunityService
{
    private readonly ApplicationContext _context = context;

    public async Task<PagedResult<CommunityListItemDTO>> GetAllByUserId(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Members
            .AsNoTracking()
            .Where(m => m.UserId == userId && m.LeftAt == null);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Join(_context.Communities,
                m => m.CommunityId,
                c => c.Id,
                (m, c) => new { Community = c, Member = m })
            .Join(_context.Users,
                x => x.Community.OwnerId,
                u => u.Id,
                (x, u) => new { x.Community, x.Member, Owner = u })
            .Join(_context.Roles,
                x => x.Member.RoleId,
                r => r.Id,
                (x, r) => new { x.Community, x.Member, x.Owner, Role = r })
            .OrderBy(x => x.Community.CreatedAt)
            .Select(x => new CommunityListItemDTO(
                x.Community.Id, x.Community.Name,
                new UserRefDTO(x.Owner.Id, x.Owner.Username),
                x.Community.Members.Count(m => m.LeftAt == null),
                new RoleRefDTO(x.Role.Id, x.Role.Name),
                x.Community.OwnerId == userId))
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<CommunityListItemDTO>
        {
            Items = items,
            PageNumber = page,
            PageSize = pageSize,
            TotalCount = totalCount,
        };
    }

    public async Task<PagedResult<CommunitySearchItemDTO>> Search(
        string? search,
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Communities
            .AsNoTracking()
            .Join(_context.Users,
                c => c.OwnerId,
                u => u.Id,
                (c, u) => new { Community = c, Owner = u });

        if (!string.IsNullOrEmpty(search))
        {
            var escapedName = EscapeLikePattern(search.Trim());
            query = query.Where(c => EF.Functions.ILike(c.Community.Name, $"%{escapedName}%", "\\"));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(c => c.Community.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new CommunitySearchItemDTO(
                x.Community.Id,
                x.Community.Name,
                new UserRefDTO(x.Owner.Id, x.Owner.Username),
                x.Community.Members.Count,
                x.Community.Members.Any(m => m.UserId == userId && m.LeftAt == null)))
            .ToListAsync(cancellationToken);

        return new PagedResult<CommunitySearchItemDTO>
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

    public async Task<PagedResult<MemberListItemDTO>> GetAllMembersWithRoleCommunity(Guid communityId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = _context.Members
            .AsNoTracking()
            .Where(m => m.CommunityId == communityId && m.LeftAt == null)
            .Join(_context.Users,
                m => m.UserId,
                u => u.Id,
                (m, u) => new { Member = m, User = u })
            .Join(_context.Roles,
                x => x.Member.RoleId,
                r => r.Id,
                (x, r) => new { x.Member, x.User, Role = r})
            .Join(_context.Communities,
                x => x.Member.CommunityId,
                c => c.Id,
                (x, c) => new { x.Member, x.User, x.Role, Community = c})
            .OrderBy(x => x.Member.CreatedAt)
            .Select(x => new MemberListItemDTO(
                x.Member.Id,
                new UserRefDTO(x.User.Id, x.User.Username),
                new RoleRefDTO(x.Role.Id, x.Role.Name),
                x.Community.OwnerId == x.Member.UserId, x.Member.CreatedAt));

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<MemberListItemDTO>()
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = page,
            PageSize = pageSize
        };
    }

    public async Task<PagedResult<RoleListItemDTO>> GetAllRolesWithPermissions(Guid communityId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = _context.Roles
            .AsNoTracking()
            .Where(r => r.CommunityId == communityId)
            .OrderBy(r => r.Name)
            .Select(r => new RoleListItemDTO(
                r.Id,
                r.Name,
                Role.DefaultRoles.Contains(r.Name),
                r.PermissionRoles
                    .Join(_context.Permissions,
                        pr => pr.PermissionId,
                        p => p.Id,
                        (pr, p) => p.Name)
                    .ToList()));

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<RoleListItemDTO>()
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = page,
            PageSize = pageSize
        };
    }

    public async Task<CommunityDetailDTO?> GetMyDetailCommunityById(Guid id, Guid userId, CancellationToken cancellationToken = default)
    {
        return await _context.Communities
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Join(_context.Members,
                c => c.Id,
                m => m.CommunityId,
                (c, m) => new { Community = c, Member = m })
            .Where(x => x.Member.LeftAt == null && x.Member.UserId == userId)
            .Join(_context.Users,
                x => x.Community.OwnerId,
                u => u.Id,
                (x, u) => new { x.Community, x.Member, Owner = u })
            .Join(_context.Roles,
                x => x.Member.RoleId,
                r => r.Id,
                (x, r) => new { x.Community, x.Member, x.Owner, Role = r })
            .Select(x => new CommunityDetailDTO(
                x.Community.Id, x.Community.Name,
                new UserRefDTO(x.Owner.Id, x.Owner.Username),
                x.Community.CreatedAt,
                x.Community.Members.Count(m => m.LeftAt == null),
                new MyMembershipDTO(
                    x.Member.Id, x.Member.CreatedAt, x.Community.OwnerId == userId,
                    new RoleRefDTO(x.Role.Id, x.Role.Name),
                    _context.PermissionRoles
                        .Where(pr => pr.RoleId == x.Role.Id)
                        .Join(_context.Permissions,
                            pr => pr.PermissionId,
                            p => p.Id,
                            (pr, p) => p.Name)
                        .ToList())))
            .SingleOrDefaultAsync(cancellationToken);
    }
}
