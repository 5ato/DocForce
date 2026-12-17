using DocForce.Application.DTOs;
using DocForce.Application.Interfaces.Services;
using DocForce.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace DocForce.Infrastructure.Services;

public class EFReadUserService(ApplicationContext context) : IReadUserService
{
    private readonly ApplicationContext _context = context;
    public async Task<UserProfileDTO?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Users
            .AsNoTracking()
            .Where(u => u.Id == id)
            .Select(u => new UserProfileDTO(u.Id, u.Username, u.CreatedAt))
            .FirstOrDefaultAsync(cancellationToken);
    }
}
