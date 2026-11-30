using DocForce.Application.Interfaces.Repositories;
using DocForce.Domain.Entities;
using DocForce.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace DocForce.Infrastructure.Repositories;

public class MemberRepository : IMemberRepository
{
    private readonly ApplicationContext _context;

    public MemberRepository(ApplicationContext context)
    {
        _context = context;
    }

    public async Task AddAsync(Member member, CancellationToken cancellationToken = default)
    {
        await _context.Members.AddAsync(member, cancellationToken);
    }

    public async Task<bool> ExistsAsync(Guid userId, Guid communityId, CancellationToken cancellationToken = default)
    {
        return await _context.Members
            .AnyAsync(m => m.UserId == userId && m.CommunityId == communityId, cancellationToken);
    }
}
