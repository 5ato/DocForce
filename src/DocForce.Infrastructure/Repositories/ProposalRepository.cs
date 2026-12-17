using DocForce.Domain.Proposals;
using DocForce.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace DocForce.Infrastructure.Repositories;

public class ProposalRepository(ApplicationContext context) : IProposalRepository
{
    private readonly ApplicationContext _context = context;

    public async Task AddAsync(Proposal proposal, CancellationToken cancellationToken = default)
    {
        await _context.Proposals.AddAsync(proposal, cancellationToken);
    }

    public async Task<Proposal?> GetProposalById(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Proposals
            .Include(p => p.Votes)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public async Task<Guid?> GetCommunityIdByProposalId(Guid proposalId, CancellationToken cancellationToken = default)
    {
        return await _context.Proposals
            .AsNoTracking()
            .Where(p => p.Id == proposalId)
            .Join(_context.Documents,
                p => p.DocumentId,
                d => d.Id,
                (p, d) => d)
            .Select(d => (Guid?)d.CommunityId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> IsAuthor(Guid proposalId, Guid authorid, CancellationToken cancellationToken = default)
    {
        return await _context.Proposals.AnyAsync(p => p.Id == proposalId && p.AuthorId == authorid, cancellationToken);
    }

    public async Task<bool> IsActiveAuthor(Guid proposalId, Guid authorId, CancellationToken cancellationToken = default)
    {
        return await _context.Proposals
            .AsNoTracking()
            .Where(p => p.Id == proposalId && p.AuthorId == authorId)
            .Join(_context.Documents,
                p => p.DocumentId,
                d => d.Id,
                (p, d) => d)
            .Where(d => d.DeletedAt == null)
            .Join(_context.Members,
                d => new { d.CommunityId, UserId = authorId },
                m => new { m.CommunityId, m.UserId },
                (d, m) => m)
            .AnyAsync(m => m.LeftAt == null, cancellationToken);
    }

    public async Task<List<Proposal>> ListOpenByDocument(Guid documentId, CancellationToken cancellationToken = default)
    {
        return await _context.Proposals
            .Where(p => p.DocumentId == documentId && p.Status == ProposalStatus.Open)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Proposal>> ListOpenByVoter(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _context.Proposals
            .Include(p => p.Votes)
            .Where(p => p.Status == ProposalStatus.Open 
                    && p.Votes.Any(v => v.UserId == userId && v.Decision == VoteDecision.Pending))
            .ToListAsync(cancellationToken);
    }
}
