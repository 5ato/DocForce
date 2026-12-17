using DocForce.Domain.Communities;
using DocForce.Domain.Permissions;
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

    public async Task<Community?> GetById(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Communities
            .Include(c => c.Members)
                .ThenInclude(m => m.Role)
            .Include(c => c.Roles)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public Task DeleteAsync(Community community, CancellationToken cancellationToken = default)
    {
        _context.Communities.Remove(community);
        return Task.CompletedTask;
    }

    public async Task<int> GetCountCommunityPerUser(Guid ownerId, CancellationToken cancellationToken = default)
    {
        return await _context.Communities.CountAsync(c => c.OwnerId == ownerId, cancellationToken);
    }

    public async Task<bool> ExistsMember(Guid userId, Guid communityId, CancellationToken cancellationToken = default)
    {
        return await _context.Members
            .AnyAsync(m => m.UserId == userId
                        && m.CommunityId == communityId
                        && m.LeftAt == null, cancellationToken);
    }

    public async Task<bool> IsOwner(Guid communityId, Guid userId, CancellationToken cancellationToken = default)
    {
        return await _context.Communities
            .AsNoTracking()
            .AnyAsync(c => c.Id == communityId && c.OwnerId == userId, cancellationToken);
    }

    public Task AddMemberAsync(Member member, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public async Task<bool> ExistById(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Communities
            .AnyAsync(c => c.Id == id, cancellationToken);
    }

    public async Task<bool> ExistRoleInCommunity(Guid roleId, Guid communityId, CancellationToken cancellationToken = default)
    {
        return await _context.Roles
            .AnyAsync(r => r.CommunityId == communityId && r.Id == roleId, cancellationToken);
    }

    public async Task<IList<Member>> GetMemberCanVote(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Members
            .Where(m => m.CommunityId == id &&
                m.LeftAt == null && 
                m.Role!.PermissionRoles.Any(pr => pr.PermissionId == Permission.ProposalVoteId))
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> HasAnyDocument(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Documents
            .AsNoTracking()
            .AnyAsync(d => d.CommunityId == id, cancellationToken);
    }

    public async Task<bool> ExistsMemberForDocument(Guid userId, Guid documentId, CancellationToken cancellationToken = default)
    {
        return await _context.Documents
            .AsNoTracking()
            .Where(d => d.Id == documentId && d.DeletedAt == null)
            .Join(_context.Members,
                d => new { d.CommunityId, UserId = userId },
                m => new { m.CommunityId, m.UserId },
                (d, m) => new { Document = d, Member = m })
            .Where(x => x.Member.LeftAt == null)
            .AnyAsync(cancellationToken);
    }
}
