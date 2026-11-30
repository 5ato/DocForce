using DocForce.API.Extensions;
using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.DTOs.User;
using DocForce.Application.Features.User.Commands;
using DocForce.Application.Features.User.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace DocForce.API.Controllers;

[ApiController]
[Route("/api/v1/users")]
public class UserController : ControllerBase
{
    private readonly ISender _sender;

    public UserController(ISender sender)
    {
        _sender = sender;
    }

    [HttpGet]
    [Route("me/")]
    [Authorize]
    public async Task<IActionResult> GetMe(
        CancellationToken cancellationToken = default)
    {
        var userId = User.GetUserId();
        var result = await _sender.Send(new GetUserQuery(userId), cancellationToken);

        return result.ToActionResult();
    }

    [HttpPatch]
    [Route("me/")]
    [Authorize]
    public async Task<IActionResult> ChangeMe(
        [FromBody] UpdateUserRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = User.GetUserId();
        var command = new ChangeUserCommand(userId, request.Username);

        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult();
    }
}
