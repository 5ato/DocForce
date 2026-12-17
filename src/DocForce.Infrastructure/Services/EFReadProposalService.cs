using DocForce.Application.DTOs;
using DocForce.Application.Interfaces.Services;
using DocForce.Domain.Proposals;
using DocForce.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace DocForce.Infrastructure.Services;

public class EFReadProposalService(ApplicationContext context) : IReadProposalService
{
    private readonly ApplicationContext _context = context;

    public async Task<PagedResult<MyProposalListItemDTO>> GetAllMyProposals(
        int page, int pageSize, Guid authorId, ProposalStatus? status = null, Guid? communityId = null, CancellationToken cancellationToken = default)
    {
        var query = _context.Proposals
            .AsNoTracking()
            .Where(p => p.AuthorId == authorId)
            .Join(_context.Documents,
                p => p.DocumentId,
                d => d.Id,
                (p, d) => new { Proposal = p, Document = d })
            .Join(_context.Communities,
                x => x.Document.CommunityId,
                c => c.Id,
                (x, c) => new { x.Proposal, x.Document, Community = c })
            .OrderBy(x => x.Proposal.ExpiresAt)
            .AsQueryable();

        if (status != null)
            query = query.Where(x => x.Proposal.Status == status);

        if (communityId != null)
            query = query.Where(x => x.Community.Id == communityId);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Select(x => new MyProposalListItemDTO(
                x.Proposal.Id, x.Proposal.Title, x.Proposal.Description, x.Proposal.Status,
                new DocumentRefDTO(
                    x.Document.Id, x.Document.CommunityId, x.Document.Slug),
                new CommunityRefDTO(x.Community.Id, x.Community.Name),
                x.Proposal.CreatedAt, x.Proposal.ExpiresAt, x.Proposal.ClosedAt,
                new VoteTallyDTO(
                    x.Proposal.Votes.Count(p => p.Decision == VoteDecision.Approve),
                    x.Proposal.Votes.Count(p => p.Decision == VoteDecision.Pending),
                    x.Proposal.Votes.Count(p => p.Decision == VoteDecision.Reject)),
                _context.VersionDocuments
                    .Where(v => v.ProposalId == x.Proposal.Id)
                    .Select(v => new VersionRefDTO(v.Id, v.Version))
                    .FirstOrDefault()))
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<MyProposalListItemDTO>()
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = page,
            PageSize = pageSize
        };
    }

    public async Task<PagedResult<PendingVoteListItemDTO>> GetAllWaitingMyVote(
        Guid userId, int page, int pageSize, Guid? communityId = null, CancellationToken cancellationToken = default)
    {
        var query = _context.ProposalVotes
            .AsNoTracking()
            .Join(_context.Proposals,
                v => v.ProposalId,
                p => p.Id,
                (v, p) => new { Vote = v, Proposal = p })
            .Join(_context.Users,
                x => x.Proposal.AuthorId,
                u => u.Id,
                (x, u) => new { x.Vote, x.Proposal, Author = u })
            .Join(_context.Documents,
                x => x.Proposal.DocumentId,
                d => d.Id,
                (x, d) => new { x.Vote, x.Proposal, x.Author, Document = d })
            .Where(x => x.Vote.UserId == userId
                && x.Vote.Decision == VoteDecision.Pending
                && x.Proposal.Status == ProposalStatus.Open
                && x.Proposal.ExpiresAt > DateTime.UtcNow
                && x.Document.DeletedAt == null)
            .Join(_context.Communities,
                x => x.Document.CommunityId,
                c => c.Id,
                (x, c) => new { x.Vote, x.Proposal, x.Author, x.Document, Community = c })
            .Where(x => x.Community.Members.Any(m => m.LeftAt == null && m.UserId == userId))
            .OrderBy(x => x.Proposal.ExpiresAt)
            .AsQueryable();

        if (communityId != null)
            query = query.Where(x => x.Community.Id == communityId);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query.Select(x => new PendingVoteListItemDTO(
                x.Proposal.Id, x.Proposal.Title, x.Proposal.Description,
                new UserRefDTO(x.Author.Id, x.Author.Username),
                new DocumentRefDTO(
                    x.Document.Id, x.Document.CommunityId, x.Document.Slug),
                new CommunityRefDTO(x.Community.Id, x.Community.Name),
                x.Vote.CreatedAt, x.Proposal.ExpiresAt,
                x.Proposal.Status == ProposalStatus.Open && x.Proposal.BaseVersionId != x.Document.CurrentVersionId,
                new VoteTallyDTO(
                    x.Proposal.Votes.Count(p => p.Decision == VoteDecision.Approve),
                    x.Proposal.Votes.Count(p => p.Decision == VoteDecision.Pending),
                    x.Proposal.Votes.Count(p => p.Decision == VoteDecision.Reject))))
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<PendingVoteListItemDTO>()
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = page,
            PageSize = pageSize
        };
    }

    public async Task<ProposalDetailDTO?> GetProposalById(Guid id, Guid userId, CancellationToken cancellationToken = default)
    {
        return await _context.Proposals
            .AsNoTracking()
            .Where(p => p.Id == id)
            .Join(_context.Users,
                p => p.AuthorId,
                u => u.Id,
                (p, u) => new { Proposal = p, Author = u })
            .Join(_context.Documents,
                x => x.Proposal.DocumentId,
                d => d.Id,
                (x, d) => new { x.Proposal, x.Author, Document = d })
            .Join(_context.Members.Where(m => m.LeftAt == null),
                x => new { x.Document.CommunityId, UserId = userId },
                m => new { m.CommunityId, m.UserId },
                (x, m) => new { x.Proposal, x.Author, x.Document })
            .Join(_context.Communities,
                x => x.Document.CommunityId,
                c => c.Id,
                (x, c) => new { x.Proposal, x.Author, x.Document, Community = c})
            .Join(_context.VersionDocuments,
                x => x.Proposal.BaseVersionId,
                v => v.Id,
                (x, v) => new { x.Proposal, x.Author, x.Document, x.Community, BaseVersion = v })
            .Select(x => new ProposalDetailDTO(
                x.Proposal.Id, x.Proposal.Status, x.Proposal.Title, x.Proposal.Description,
                new UserRefDTO(x.Author.Id, x.Author.Username),
                new DocumentRefDTO(x.Document.Id, x.Document.CommunityId, x.Document.Slug),
                new ProposalBaseVersionDTO(
                    x.BaseVersion.Id, x.BaseVersion.Version, x.BaseVersion.Title, x.BaseVersion.Content),
                x.Document.CurrentVersionNumber,
                x.Proposal.Status == ProposalStatus.Open && x.Proposal.BaseVersionId != x.Document.CurrentVersionId,
                x.Proposal.Content,
                _context.VersionDocuments
                    .Where(v => v.ProposalId == x.Proposal.Id)
                    .Select(v => new VersionRefDTO(v.Id, v.Version))
                    .FirstOrDefault(),
                x.Proposal.CreatedAt, x.Proposal.ExpiresAt, x.Proposal.ClosedAt,
                new VoteTallyDTO(
                    _context.ProposalVotes.Count(v => v.ProposalId == x.Proposal.Id && v.Decision == VoteDecision.Approve),
                    _context.ProposalVotes.Count(v => v.ProposalId == x.Proposal.Id && v.Decision == VoteDecision.Pending),
                    _context.ProposalVotes.Count(v => v.ProposalId == x.Proposal.Id && v.Decision == VoteDecision.Reject)),
                x.Proposal.Votes
                    .Join(_context.Users,
                        v => v.UserId,
                        u => u.Id,
                        (v, u) => new { User = u, Vote = v })
                    .Select(v => new ProposalVoteDTO(
                        new UserRefDTO(v.User.Id, v.User.Username),
                        v.Vote.Decision,
                        v.Vote.Comment,
                        v.Vote.DecidedAt))
                    .ToList(),
                _context.ProposalVotes
                    .Where(v => v.ProposalId == x.Proposal.Id && v.UserId == userId)
                    .Select(v => (VoteDecision?)v.Decision)
                    .FirstOrDefault(),
                new ProposalPermissionsDTO(
                    x.Proposal.Status == ProposalStatus.Open 
                        && x.Proposal.ExpiresAt > DateTime.UtcNow 
                        && _context.ProposalVotes.Any(pv =>
                            pv.ProposalId == x.Proposal.Id
                            && pv.UserId == userId
                            && pv.Decision == VoteDecision.Pending),
                    x.Proposal.Status == ProposalStatus.Open 
                        && x.Proposal.AuthorId == userId,
                    x.Proposal.Status == ProposalStatus.Open
                        && x.Community.OwnerId == userId)))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<PagedResult<ProposalListItemDTO>> GetProposals(
        Guid documentId, Guid userId, ProposalStatus? status, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = _context.Proposals
            .AsNoTracking()
            .Where(p => p.DocumentId == documentId);

        if (status != null)
            query = query.Where(p => p.Status == status);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Join(_context.Documents,
                p => p.DocumentId,
                d => d.Id,
                (p, d) => new { Proposal = p, Document = d })
            .Join(_context.VersionDocuments,
                x => x.Proposal.BaseVersionId,
                vd => vd.Id,
                (x, vd) => new { x.Proposal, x.Document, VersionDocument = vd })
            .Join(_context.Users,
                x => x.Proposal.AuthorId,
                u => u.Id,
                (x, u) => new { x.Proposal, x.Document, x.VersionDocument, Author = u })
            .OrderByDescending(x => x.Proposal.CreatedAt)
            .Select(x => new ProposalListItemDTO(
                x.Proposal.Id, x.Proposal.Title, x.Proposal.Description, x.Proposal.Status,
                new UserRefDTO(x.Author.Id, x.Author.Username),
                x.Proposal.CreatedAt, x.Proposal.ExpiresAt, x.Proposal.ClosedAt,
                x.VersionDocument.Version, 
                x.Proposal.Status == ProposalStatus.Open && x.Proposal.BaseVersionId != x.Document.CurrentVersionId,
                new VoteTallyDTO(
                    _context.ProposalVotes.Count(v => v.ProposalId == x.Proposal.Id && v.Decision == VoteDecision.Approve),
                    _context.ProposalVotes.Count(v => v.ProposalId == x.Proposal.Id && v.Decision == VoteDecision.Pending),
                    _context.ProposalVotes.Count(v => v.ProposalId == x.Proposal.Id && v.Decision == VoteDecision.Reject)),
                _context.ProposalVotes
                    .Where(v => v.ProposalId == x.Proposal.Id && v.UserId == userId)
                    .Select(v => (VoteDecision?)v.Decision)
                    .FirstOrDefault()))
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<ProposalListItemDTO>()
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = page,
            PageSize = pageSize
        };
    }
}
