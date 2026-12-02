using DocForce.Application.DTOs.Common;
using DocForce.Application.DTOs.Community;
using DocForce.Domain.Entities;

namespace DocForce.Application.Interfaces.Repositories;

public interface ICommunityRepository
{
    Task<Community?> GetById(Guid id, CancellationToken cancellationToken = default);
    Task<PagedResult<CommunityDTO>> GetAllByOwnerId(Guid ownerId, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<PagedResult<CommunitySearchListItem>> Search(string? name, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<int> GetCountCommunityPerUser(Guid ownerId, CancellationToken cancellationToken = default);

    Task AddAsync(Community community, CancellationToken cancellationToken = default);
    Task DeleteAsync(Community community, CancellationToken cancellationToken = default);
}
