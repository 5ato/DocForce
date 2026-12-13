using DocForce.Application.DTOs.User;
using DocForce.Application.Interfaces.Services;
using DocForce.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace DocForce.Infrastructure.Services;

public class EFReadUserService(ApplicationContext context) : IReadUserService
{
    private readonly ApplicationContext _context = context;
    public async Task<UserDTO?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Users
            .AsNoTracking()
            .Where(u => u.Id == id)
            .Select(u => new UserDTO(u.Id, u.Username, u.CreatedAt))
            .SingleOrDefaultAsync(cancellationToken);
    }
}
