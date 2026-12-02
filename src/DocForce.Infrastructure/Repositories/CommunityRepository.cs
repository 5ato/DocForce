using DocForce.Application.DTOs.Common;
using DocForce.Application.DTOs.Community;
using DocForce.Application.Interfaces.Repositories;
using DocForce.Domain.Entities;
using DocForce.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace DocForce.Infrastructure.Repositories;

public class CommunityRepository : ICommunityRepository
{
    private readonly ApplicationContext _context;

    public CommunityRepository(ApplicationContext context)
    {
        _context = context;
    }

    public async Task AddAsync(Community community, CancellationToken cancellationToken = default)
    {
        await _context.Communities.AddAsync(community, cancellationToken);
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

    public async Task<Community?> GetById(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Communities
            .Include(c => c.Members) // пока что так сделаем как MVP т.к. всего участников не так много, если будет больше 100, надо будет думать
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public async Task<PagedResult<CommunityDTO>> GetAllByOwnerId(
        Guid ownerId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Communities
            .AsNoTracking()
            .Where(c => c.OwnerId == ownerId)
            .AsQueryable();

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

    public Task DeleteAsync(Community community, CancellationToken cancellationToken = default)
    {
        _context.Communities.Remove(community);
        return Task.CompletedTask;
    }
}
