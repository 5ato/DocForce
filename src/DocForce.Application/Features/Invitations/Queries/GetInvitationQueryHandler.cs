using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.DTOs;
using DocForce.Application.Interfaces.Services;
using DocForce.Domain.Common;
using DocForce.Domain.Common.Errors;

namespace DocForce.Application.Features.Invitations.Queries;

public record GetInvitationQuery(
    Guid UserId,
    string Token) : IRequest<Result<InvitationPreviewDTO>>;

public class GetInvitationQueryHandler : IRequestHandler<GetInvitationQuery, Result<InvitationPreviewDTO>>
{
    private readonly IReadInvitationService _readInvitationService;
    private readonly IInvitationLinkService _invitationLinkService;

    public GetInvitationQueryHandler
        (IReadInvitationService readInvitationService, 
        IInvitationLinkService invitationLinkService)
    {
        _readInvitationService = readInvitationService;
        _invitationLinkService = invitationLinkService;
    }

    public async ValueTask<Result<InvitationPreviewDTO>> Handle(GetInvitationQuery request, CancellationToken cancellationToken = default)
    {
        if (!_invitationLinkService.TryParse(request.Token, out var invitationId))
            return Result.Failure<InvitationPreviewDTO>(new BadRequestError("Invitation.Token", "Incorrect invitation token"));

        var result = await _readInvitationService.GetDetailInvitation(invitationId, request.UserId, cancellationToken);

        if (result == null)
            return Result.Failure<InvitationPreviewDTO>(new NotFoundError("Invitation.NotFound", "Invitation not found"));

        return Result.Success(result);
    }
}
