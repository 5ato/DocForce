using DocForce.API.Extensions;
using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.Features.Invitations.Commands;
using DocForce.Application.Features.Invitations.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DocForce.API.Controllers;

[ApiController]
[Route("/api/v1/invitations")]
public class InvitationController(ISender sender) : ControllerBase
{
    private readonly ISender _sender = sender;

    [HttpGet]
    [Authorize]
    [Route("{token}")]
    public async Task<IActionResult> GetInvitation(
        [FromRoute] string token,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(new GetInvitationQuery(token), cancellationToken);

        return result.ToActionResult();
    }

    [HttpPost]
    [Authorize]
    [Route("{token}/accept")]
    public async Task<IActionResult> AcceptInvitation(
        [FromRoute] string token,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(new AcceptInvitationCommand(token, User.GetUserId()), cancellationToken);

        return result.ToActionResult();
    }
}
