namespace DocForce.Domain.Invitations;

public interface IInvitationRepository
{
    Task<Invitation?> GetById(Guid id, CancellationToken cancellationToken = default);
    Task AddAsync(Invitation invitation, CancellationToken cancellationToken = default);
}
