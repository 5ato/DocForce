using DocForce.Application.DTOs.User;

namespace DocForce.Application.Interfaces.Services;

public interface IReadUserService
{
    Task<UserDTO?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
}
