using DocForce.API.Attributes;
using DocForce.API.Authorization;
using DocForce.API.Extensions;
using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.DTOs;
using DocForce.Application.Features.Documents.Commands;
using DocForce.Application.Features.Documents.Queries;
using DocForce.Application.Features.Proposals.Commands;
using DocForce.Application.Features.Proposals.Queries;
using DocForce.Domain.Permissions;
using DocForce.Domain.Proposals;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DocForce.API.Controllers;

[ApiController]
[Route("api/v1/documents")]
public class DocumentController(ISender sender) : ControllerBase
{
    private readonly ISender _sender = sender;

    [HttpGet]
    [Authorize(AuthorizationPolicies.DocumentMember)]
    [Route("{documentId:guid}")]
    [ProducesResponseType<DocumentDetailDTO>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDocument(
        [FromRoute] Guid documentId,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(new GetDocumentQuery(documentId, User.GetUserId()), cancellationToken);

        return result.ToActionResult();
    }

    [HttpDelete]
    [RequirePermission(Permission.DocumentDelete, ResourceScope.Document)]
    [Route("{documentId:guid}")]
    [ProducesResponseType<NoContentResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteDocument(
        [FromRoute] Guid documentId,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(new DeleteDocumentCommand(documentId), cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet]
    [Route("{documentId:guid}/versions")]
    [RequirePermission(Permission.DocumentRead, ResourceScope.Document)]
    [ProducesResponseType<VersionTimelineDTO>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDocumentVersions(
        [FromRoute] Guid documentId,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(new GetDocumentVersionsQuery(documentId), cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet]
    [Route("{documentId:guid}/versions/{version:int}")]
    [RequirePermission(Permission.DocumentRead, ResourceScope.Document)]
    [ProducesResponseType<VersionDetailDTO>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDocumentVersion(
        [FromRoute] Guid documentId,
        [FromRoute] int version,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(new GetDocumentVersionQuery(documentId, version), cancellationToken);

        return result.ToActionResult();
    }

    [HttpPost]
    [RequirePermission(Permission.ProposalCreate, ResourceScope.Document)]
    [Route("{documentId:guid}/proposals")]
    [ProducesResponseType<NoContentResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> CreateProposal(
        [FromRoute] Guid documentId,
        [FromBody] CreateProposalRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(
            new CreateProposalCommand(
                documentId,
                User.GetUserId(),
                request.BaseVersionId,
                request.Title,
                request.Content,
                request.ExpiresAt,
                request.Description),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet]
    [Authorize(AuthorizationPolicies.DocumentMember)]
    [Route("{documentId:guid}/proposals")]
    [ProducesResponseType<PagedResult<ProposalListItemDTO>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetProposals(
        [FromRoute] Guid documentId,
        [FromQuery] ProposalStatus? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(
            new GetProposalsQuery(documentId, User.GetUserId(), status, page, pageSize), 
            cancellationToken);

        return Ok(result);
    }

    [HttpPost]
    [RequirePermission(Permission.ProposalCreate, ResourceScope.Document)]
    [Route("{documentId:guid}/rollback")]
    [ProducesResponseType<Guid>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Rollback(
        [FromRoute] Guid documentId,
        [FromBody] RollbackVersionDocumentRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(
            new RollbackCommand(
                documentId, 
                request.TargetVersionId, 
                User.GetUserId(), 
                request.ExpiresAt, 
                request.Description), 
            cancellationToken);

        return result.ToActionResult();
    }
}
