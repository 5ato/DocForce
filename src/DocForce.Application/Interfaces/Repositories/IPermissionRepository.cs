using DocForce.Domain.Entities;

namespace DocForce.Application.Interfaces.Repositories;

public interface IPermissionRepository
{
    Task<IList<Permission>> GetByNames(IList<string> names, CancellationToken cancellationToken = default);
    Task<IList<Permission>> GetDefaultPermissions(CancellationToken cancellationToken = default);
    Task<bool> HasPermission(Guid userId, Guid communityId, string permissionName, CancellationToken cancellationToken = default);
}
