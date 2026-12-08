using DocForce.Application.DTOs.Common;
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
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public async Task<PagedResult<ProposalListItemDTO>> GetProposals(
        Guid documentId, ProposalStatus? status, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = _context.Proposals
            .AsNoTracking()
            .Where(p => p.DocumentId == documentId);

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
                        p.Votes.Count(p => p.Decision == VoteDecision.Reject))))
            .OrderBy(p => p.ExpiresAt)
                .ThenBy(p => p.Title)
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
