using DocForce.Domain.Invitations;
using DocForce.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace DocForce.Infrastructure.Repositories;

internal class InvitationRepository(ApplicationContext context) : IInvitationRepository
{
    private readonly ApplicationContext _context = context;

    public async Task AddAsync(Invitation invitation, CancellationToken cancellationToken = default)
    {
        await _context.Invitations.AddAsync(invitation, cancellationToken);
    }

    public async Task<Invitation?> GetById(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Invitations.FirstOrDefaultAsync(i => i.Id == id, cancellationToken);
    }
}
