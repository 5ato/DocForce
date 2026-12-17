using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.DTOs;
using DocForce.Application.Interfaces.Services;
using DocForce.Domain.Common;
using DocForce.Domain.Common.Errors;

namespace DocForce.Application.Features.Invitations.Queries;

public record GetInvitationTokenQuery(
    Guid InvitationId) : IRequest<Result<InvitationTokenResponse>>;

public class GetInvitationTokenQueryHandler : IRequestHandler<GetInvitationTokenQuery, Result<InvitationTokenResponse>>
{
    private readonly IInvitationLinkService _invitationLinkService;
    private readonly IReadInvitationService _readInvitationService;

    public GetInvitationTokenQueryHandler(
        IInvitationLinkService invitationLinkService,
        IReadInvitationService readInvitationService)
    {
        _invitationLinkService = invitationLinkService;
        _readInvitationService = readInvitationService;
    }

    public async ValueTask<Result<InvitationTokenResponse>> Handle(GetInvitationTokenQuery request, CancellationToken cancellationToken = default)
    {
        if (!await _readInvitationService.ExistInvitation(request.InvitationId, cancellationToken))
            return Result.Failure<InvitationTokenResponse>(new NotFoundError("Invitation.NotFound", "Invitation not founded"));

        var token = _invitationLinkService.CreateToken(request.InvitationId);

        return new InvitationTokenResponse(token);
    }
}
