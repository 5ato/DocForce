using DocForce.API.Attributes;
using DocForce.API.Extensions;
using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.DTOs.Community;
using DocForce.Application.Features.Communities.Queries;
using DocForce.Application.Features.Community.Commands;
using DocForce.Application.Features.Community.Queries;
using DocForce.Domain.Entities;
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
    public async Task<IActionResult> SearchCommunity(
        [FromQuery] SearchCommunityQuery query,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(query, cancellationToken);

        return Ok(result);
    }

    [HttpPost]
    [Authorize]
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
    public async Task<IActionResult> GetMyCommunities(
        CancellationToken cancellationToken = default)
    {
        var ownerId = User.GetUserId();

        var result = await _sender.Send(new GetMyCommunitiesQuery(ownerId), cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet]
    [Authorize("CommunityMemberOnly")]
    [Route("{communityId:guid}")]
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
    public async Task<IActionResult> ChangeCommunity(
        [FromRoute] Guid communityId,
        [FromBody] CommunityChangeRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(new ChangeCommunityCommand(communityId, request.Name));

        return result.ToActionResult();
    }

    [HttpDelete]
    [Authorize("OwnerCommunityOnly")]
    [Route("{communityId:guid}")]
    public async Task<IActionResult> DeleteCommunity(
        [FromRoute] Guid communityId,
        CancellationToken cancellationToken = default)
    {
        var userId = User.GetUserId();

        var result = await _sender.Send(new DeleteCommunityCommand(communityId, userId), cancellationToken);

        return result.ToActionResult();
    }

    [HttpPost]
    [Route("add/")]
    public async Task<IActionResult> AddMember(
        [FromBody] AddMemberInCommunityCommand command,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult();
    }
}
