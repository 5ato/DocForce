using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.DTOs.Common;
using DocForce.Application.DTOs.Permission;
using DocForce.Application.Features.Permission.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DocForce.API.Controllers;

[ApiController]
[Route("api/v1/permissions")]
public class PermissionController : ControllerBase
{
    private readonly ISender _sender;
    public PermissionController(ISender sender)
    {
        _sender = sender;
    }

    [HttpGet]
    [Authorize]
    [ProducesResponseType<PagedResult<PermissionDTO>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPermissions(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(new GetPermissionsQuery(page, pageSize), cancellationToken);

        return Ok(result);
    }
}
