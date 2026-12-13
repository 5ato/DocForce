namespace DocForce.Domain.Permissions;

public interface IPermissionRepository
{
    Task<IList<Permission>> GetByNames(IList<string> names, CancellationToken cancellationToken = default);
    Task<IList<Permission>> GetDefaultPermissions(CancellationToken cancellationToken = default);
    Task<bool> HasCommunityPermission(Guid userId, Guid communityId, string permissionName, CancellationToken cancellationToken = default);
    Task<bool> HasDocumentPermission(Guid userId, Guid documentId, string permissionName, CancellationToken cancellationToken = default);
}
