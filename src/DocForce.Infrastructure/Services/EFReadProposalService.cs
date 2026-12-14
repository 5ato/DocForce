using DocForce.Application.DTOs.Common;
using DocForce.Application.DTOs.Community;
using DocForce.Application.DTOs.Document;
using DocForce.Application.DTOs.Proposal;
using DocForce.Application.DTOs.User;
using DocForce.Application.Interfaces.Services;
using DocForce.Domain.Proposals;
using DocForce.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace DocForce.Infrastructure.Services;

public class EFReadProposalService(ApplicationContext context) : IReadProposalService
{
    private readonly ApplicationContext _context = context;

    public async Task<PagedResult<MyProposalDetailListItemDTO>> GetAllMyProposals(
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
            .Select(x => new MyProposalDetailListItemDTO(
                x.Proposal.Id, x.Proposal.Title, x.Proposal.Description, x.Proposal.Status,
                new DocumentDTO(
                    x.Document.Id, x.Document.OwnerId, x.Document.CommunityId,
                    x.Document.Slug, x.Document.CurrentVersionId, x.Document.CurrentVersionNumber),
                new CommunityDTO(x.Community.Id, x.Community.Name, x.Community.OwnerId),
                x.Proposal.CreatedAt, x.Proposal.ExpiresAt, x.Proposal.ClosedAt,
                new VoteTallyDTO(
                    x.Proposal.Votes.Count(p => p.Decision == VoteDecision.Approve),
                    x.Proposal.Votes.Count(p => p.Decision == VoteDecision.Pending),
                    x.Proposal.Votes.Count(p => p.Decision == VoteDecision.Reject))))
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<MyProposalDetailListItemDTO>()
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = page,
            PageSize = pageSize
        };
    }

    public async Task<PagedResult<WaitingVoteDetailListItemDTO>> GetAllWaitingMyVote(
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

        var items = await query.Select(x => new WaitingVoteDetailListItemDTO(
                x.Vote.Id, x.Proposal.Id, x.Proposal.Title, x.Proposal.Description,
                new UserDTO(x.Author.Id, x.Author.Username, x.Author.CreatedAt),
                new DocumentDTO(
                    x.Document.Id, x.Document.OwnerId, x.Document.CommunityId,
                    x.Document.Slug, x.Document.CurrentVersionId, x.Document.CurrentVersionNumber),
                new CommunityDTO(x.Community.Id, x.Community.Name, x.Community.OwnerId),
                x.Vote.CreatedAt, x.Proposal.ExpiresAt,
                new VoteTallyDTO(
                    x.Proposal.Votes.Count(p => p.Decision == VoteDecision.Approve),
                    x.Proposal.Votes.Count(p => p.Decision == VoteDecision.Pending),
                    x.Proposal.Votes.Count(p => p.Decision == VoteDecision.Reject))))
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<WaitingVoteDetailListItemDTO>()
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = page,
            PageSize = pageSize
        };
    }

    public async Task<ProposalDetailDTO?> GetProposalById(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Proposals
            .AsNoTracking()
            .Join(_context.Users,
                p => p.AuthorId,
                u => u.Id,
                (p, u) => new ProposalDetailDTO(
                    p.Id, p.Title, p.Content, p.Description, p.ClosedAt, p.Status,
                    new UserDTO(u.Id, u.Username, u.CreatedAt),
                    p.CreatedAt, p.ExpiresAt, p.BaseVersionId,
                    new VoteTallyDTO(
                        p.Votes.Count(p => p.Decision == VoteDecision.Approve),
                        p.Votes.Count(p => p.Decision == VoteDecision.Pending),
                        p.Votes.Count(p => p.Decision == VoteDecision.Reject))))
            .FirstOrDefaultAsync(p => p.ProposalId == id, cancellationToken);
    }

    public async Task<PagedResult<ProposalListItemDTO>> GetProposals(
        Guid documentId, Guid userId, ProposalStatus? status, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = _context.Proposals
            .AsNoTracking()
            .Where(p => p.DocumentId == documentId)
            .OrderBy(p => p.ExpiresAt)
                .ThenBy(p => p.Title)
            .AsQueryable();

        if (status != null)
            query = query.Where(p => p.Status == status);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Join(_context.Users,
                p => p.AuthorId,
                u => u.Id,
                (p, u) => new ProposalListItemDTO(
                    p.Id, p.Title, p.Description, p.ClosedAt, p.Status,
                    new UserDTO(u.Id, u.Username, u.CreatedAt),
                    p.CreatedAt, p.ExpiresAt, p.BaseVersionId,
                    new VoteTallyDTO(
                        p.Votes.Count(p => p.Decision == VoteDecision.Approve),
                        p.Votes.Count(p => p.Decision == VoteDecision.Pending),
                        p.Votes.Count(p => p.Decision == VoteDecision.Reject)),
                    _context.ProposalVotes.Where(pv => pv.UserId == userId).Select(pv => pv.Decision).FirstOrDefault()))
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
