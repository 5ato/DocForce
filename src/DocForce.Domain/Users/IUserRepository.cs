namespace DocForce.Domain.Users;

public interface IUserRepository
{
    Task<User?> GetByRefreshToken(string token, CancellationToken cancellationToken = default);
    Task<bool> ExistByUsername(string Username, CancellationToken cancellationToken = default);
    Task<bool> UserExistById(Guid userId, CancellationToken cancellationToken = default);
    Task<User?> GetByUsername(string Username, CancellationToken cancellationToken = default);
    Task<User?> GetUserById(Guid id, CancellationToken cancellationToken = default);

    Task AddAsync(User user, CancellationToken cancellationToken = default);
}
