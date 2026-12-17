using DocForce.API.Attributes;
using DocForce.API.Authorization;
using DocForce.API.Extensions;
using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.DTOs;
using DocForce.Application.Features.Proposals.Commands;
using DocForce.Application.Features.Proposals.Queries;
using DocForce.Domain.Permissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DocForce.API.Controllers;

[ApiController]
[Route("api/v1/proposals")]
public class ProposalController(ISender sender) : ControllerBase
{
    private readonly ISender _sender = sender;

    [HttpGet]
    [Authorize(AuthorizationPolicies.ProposalMember)]
    [Route("{proposalId:guid}")]
    [ProducesResponseType<ProposalDetailDTO>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetProposal(
        [FromRoute] Guid proposalId,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(new GetProposalQuery(User.GetUserId(), proposalId), cancellationToken);

        return result.ToActionResult();
    }

    [HttpPost]
    [RequirePermission(Permission.ProposalVote, ResourceScope.Proposal)]
    [Route("{proposalId:guid}/votes")]
    [ProducesResponseType<NoContentResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CastVote(
        [FromRoute] Guid proposalId,
        [FromBody] CastVoteRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(
            new CastVoteCommand(proposalId, User.GetUserId(), request.Decision, request.Comment), cancellationToken);

        return result.ToActionResult();
    }

    [HttpPost]
    [Authorize(AuthorizationPolicies.ProposalAuthor)]
    [Route("{proposalId:guid}/withdraw")]
    [ProducesResponseType<NoContentResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ProposalWithdraw(
        [FromRoute] Guid proposalId,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(new WithdrawCommand(proposalId, User.GetUserId()), cancellationToken);

        return result.ToActionResult();
    }

    [HttpDelete]
    [Authorize(AuthorizationPolicies.ProposalOwner)]
    [Route("{proposalId:guid}/voters/{voterId:guid}")]
    [ProducesResponseType<NoContentResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RemoveVoter(
        [FromRoute] Guid proposalId,
        [FromRoute] Guid voterId,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(new RemoveVoterCommand(proposalId, voterId), cancellationToken);

        return result.ToActionResult();
    }
}
