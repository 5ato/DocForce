using DocForce.API.Extensions;
using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.DTOs.Common;
using DocForce.Application.DTOs.Proposal;
using DocForce.Application.DTOs.User;
using DocForce.Application.Features.Proposals.Queries;
using DocForce.Application.Features.User.Commands;
using DocForce.Application.Features.User.Queries;
using DocForce.Domain.Proposals;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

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
    [ProducesResponseType<UserDTO>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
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
    [ProducesResponseType<NoContentResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> ChangeMe(
        [FromBody] UpdateUserRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = User.GetUserId();
        var command = new ChangeUserCommand(userId, request.Username);

        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet]
    [Route("me/pending-votes")]
    [Authorize]
    [ProducesResponseType<PagedResult<WaitingVoteDetailListItemDTO>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetWaitingMyVote(
        [FromQuery] Guid? communityId = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(
            new GetAllMyWaitingVoteQuery(
                User.GetUserId(), communityId, page, pageSize), 
            cancellationToken);

        return Ok(result);
    }

    [HttpGet]
    [Route("me/proposals")]
    [Authorize]
    [ProducesResponseType<PagedResult<MyProposalDetailListItemDTO>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyProposals(
        [FromQuery] ProposalStatus? status = null,
        [FromQuery] Guid? communityId = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(
            new GetAllMyProposalsQuery(
                User.GetUserId(), status, communityId, page, pageSize),
            cancellationToken);

        return Ok(result);
    }
}
