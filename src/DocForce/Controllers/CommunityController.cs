using DocForce.API.Attributes;
using DocForce.API.Extensions;
using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.DTOs.Common;
using DocForce.Application.DTOs.Community;
using DocForce.Application.DTOs.Document;
using DocForce.Application.DTOs.Invitation;
using DocForce.Application.Features.Community.Commands;
using DocForce.Application.Features.Community.Queries;
using DocForce.Application.Features.Documents.Commands;
using DocForce.Application.Features.Documents.Queries;
using DocForce.Application.Features.Invitations.Commands;
using DocForce.Application.Features.Invitations.Queries;
using DocForce.Domain.Permissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DocForce.API.Controllers;

[ApiController]
[Route("/api/v1/communities")]
public class CommunityController : ControllerBase
{
    private readonly ISender _sender;
    public CommunityController(ISender sender)
    {
        _sender = sender;
    }

    [HttpGet]
    [Route("search/")]
    [ProducesResponseType<PagedResult<CommunitySearchListItem>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> SearchCommunity(
        [FromQuery] SearchCommunityQuery query,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(query, cancellationToken);

        return Ok(result);
    }

    [HttpPost]
    [Authorize]
    [ProducesResponseType<NoContentResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreateCommunity(
        [FromBody] CommunityCreateRequest request,
        CancellationToken cancellationToken = default)
    {
        var command = new CreateCommunityCommand(request.Name, User.GetUserId());

        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet]
    [Authorize]
    [ProducesResponseType<PagedResult<CommunityDTO>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyCommunities(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var ownerId = User.GetUserId();

        var result = await _sender.Send(new GetMyCommunitiesQuery(ownerId, page, pageSize), cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet]
    [Authorize("CommunityMemberOnly")]
    [Route("{communityId:guid}")]
    [ProducesResponseType<MyCommunityDetailDTO>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCommunity(
        [FromRoute] Guid communityId,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(new GetCommunityQuery(communityId, User.GetUserId()), cancellationToken);

        return result.ToActionResult();
    }

    [HttpPatch]
    [RequirePermission(Permission.GroupManage)]
    [Route("{communityId:guid}")]
    [ProducesResponseType<NoContentResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> ChangeCommunity(
        [FromRoute] Guid communityId,
        [FromBody] CommunityChangeRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(new ChangeCommunityCommand(communityId, request.Name), cancellationToken);

        return result.ToActionResult();
    }

    [HttpDelete]
    [Authorize("OwnerCommunityOnly")]
    [Route("{communityId:guid}")]
    [ProducesResponseType<NoContentResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteCommunity(
        [FromRoute] Guid communityId,
        CancellationToken cancellationToken = default)
    {
        var userId = User.GetUserId();

        var result = await _sender.Send(new DeleteCommunityCommand(communityId, userId), cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet]
    [Authorize("CommunityMemberOnly")]
    [Route("{communityId:guid}/members")]
    [ProducesResponseType<PagedResult<MemberWithRolesDTO>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMembers(
        [FromRoute] Guid communityId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(new GetMembersWithRoleQuery(communityId, page, pageSize), cancellationToken);

        return Ok(result);
    }

    [HttpPatch]
    [RequirePermission(Permission.MemberManage)]
    [Route("{communityId:guid}/members/{memberId:guid}")]
    [ProducesResponseType<NoContentResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ChangeMemberRole(
        [FromBody] ChangeMemberRoleRequest request,
        [FromRoute] Guid communityId,
        [FromRoute] Guid memberId,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(new ChangeMemberRoleCommand(communityId, memberId, request.RoleId), cancellationToken);

        return result.ToActionResult();
    }

    [HttpDelete]
    [RequirePermission(Permission.MemberManage)]
    [Route("{communityId:guid}/members/{memberId:guid}")]
    [ProducesResponseType<NoContentResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ExcludeMember(
        [FromRoute] Guid communityId,
        [FromRoute] Guid memberId,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(new ExcludeMemberCommand(communityId, memberId), cancellationToken);

        return result.ToActionResult();
    }

    [HttpDelete]
    [Authorize("CommunityMemberOnly")]
    [Route("{communityId:guid}/members/me")]
    [ProducesResponseType<NoContentResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> LeaveFromCommunity(
        [FromRoute] Guid communityId,
        CancellationToken cancellationToken = default)
    {
        var userId = User.GetUserId();

        var result = await _sender.Send(new LeaveFromCommunityCommand(communityId, userId), cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet]
    [Authorize("CommunityMemberOnly")]
    [Route("{communityId:guid}/roles")]
    [ProducesResponseType<PagedResult<RoleWithPermissionsDTO>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> RolesWithPermissions(
        [FromRoute] Guid communityId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(new RolesWithPermissionsQuery(communityId, page, pageSize), cancellationToken);

        return Ok(result);
    }

    [HttpPost]
    [RequirePermission(Permission.MemberManage)]
    [Route("{communityId:guid}/invitations")]
    [ProducesResponseType<NoContentResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> CreateInvitation(
        [FromRoute] Guid communityId,
        [FromBody] CreateInvitationRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(
            new CreateInvitationCommand(
                communityId,
                request.RoleId,
                request.ExpiresAt,
                request.MaxUses,
                User.GetUserId()),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet]
    [RequirePermission(Permission.MemberManage)]
    [Route("{communityId:guid}/invitations")]
    [ProducesResponseType<PagedResult<InvitationDTO>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetInvitations(
        [FromRoute] Guid communityId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(new GetInvitationsQuery(communityId, page, pageSize), cancellationToken);

        return Ok(result);
    }

    [HttpDelete]
    [RequirePermission(Permission.MemberManage)]
    [Route("{communityId:guid}/invitations/{invitationId:guid}")]
    [ProducesResponseType<NoContentResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RevokeInvitation(
        [FromRoute] Guid communityId,
        [FromRoute] Guid invitationId,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(new RevokeInvitationCommand(communityId, invitationId), cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet]
    [Authorize("CommunityMemberOnly")]
    [Route("{communityId:guid}/documents")]
    [ProducesResponseType<PagedResult<DocumentListItemDTO>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDocuments(
        [FromRoute] Guid communityId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(new GetDocumentsQuery(communityId, page, pageSize), cancellationToken);

        return Ok(result);
    }

    [HttpPost]
    [RequirePermission(Permission.DocumentCreate)]
    [Route("{communityId:guid}/documents")]
    [ProducesResponseType<NoContentResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> CreateDocument(
        [FromRoute] Guid communityId,
        [FromBody] DocumentCreateRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(
            new CreateDocumentCommand(communityId, User.GetUserId(), request.Slug, request.Title, request.Content),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet]
    [Authorize("CommunityMemberOnly")]
    [Route("{communityId:guid}/documents/by-slug/{slug}")]
    [ProducesResponseType<DocumentDetailUserView>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDocumentBySlug(
        [FromRoute] Guid communityId,
        [FromRoute] string slug,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(
            new GetDocumentBySlugQuery(
                communityId, User.GetUserId(), slug), 
            cancellationToken);

        return result.ToActionResult();
    }
}
