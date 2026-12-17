using DocForce.Application.DTOs;

namespace DocForce.Application.Interfaces.Services;

public interface IReadUserService
{
    Task<UserProfileDTO?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
}
