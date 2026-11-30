using DocForce.Domain.Entities;

namespace DocForce.Application.Interfaces.Repositories;

public interface IMemberRepository
{
    public Task<bool> ExistsAsync(Guid userId, Guid communityId, CancellationToken cancellationToken = default);
    public Task AddAsync(Member member, CancellationToken cancellationToken = default);
}
