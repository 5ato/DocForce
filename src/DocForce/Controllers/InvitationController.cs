using DocForce.API.Extensions;
using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.DTOs;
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
    [ProducesResponseType<InvitationPreviewDTO>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetInvitation(
        [FromRoute] string token,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(new GetInvitationQuery(User.GetUserId(), token), cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet]
    [Authorize]
    [Route("{invitationId:guid}")]
    [ProducesResponseType<InvitationTokenResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetInvitationToken(
        [FromRoute] Guid invitationId,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(new GetInvitationTokenQuery(invitationId), cancellationToken);

        return result.ToActionResult();
    }

    [HttpPost]
    [Authorize]
    [Route("{token}/accept")]
    [ProducesResponseType<NoContentResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AcceptInvitation(
        [FromRoute] string token,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(new AcceptInvitationCommand(token, User.GetUserId()), cancellationToken);

        return result.ToActionResult();
    }
}
