using DocForce.Application.DTOs.Common;
using DocForce.Application.DTOs.Permission;
using DocForce.Application.Interfaces.Services;
using DocForce.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace DocForce.Infrastructure.Services;

internal class EFReadPermissionService(ApplicationContext context) : IReadPermissionService
{
    private readonly ApplicationContext _context = context;

    public async Task<PagedResult<PermissionDTO>> GetPermissionsAsync(int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = _context.Permissions
            .AsNoTracking()
            .Select(p => new PermissionDTO(p.Id, p.Name));

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<PermissionDTO>()
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = page,
            PageSize = pageSize
        };
    }
}
