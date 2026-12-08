using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.Interfaces;
using DocForce.Domain.Common;
using DocForce.Domain.Common.Errors;
using DocForce.Domain.Invitations;

namespace DocForce.Application.Features.Invitations.Commands;

public record RevokeInvitationCommand(
    Guid CommunityId,
    Guid InvitationId) : IRequest<Result>;

public class RevokeInvitationCommandHandler : IRequestHandler<RevokeInvitationCommand, Result>
{
    private readonly IInvitationRepository _invitationRepository;
    private readonly IUnitOfWork _unitOfWork;

    public RevokeInvitationCommandHandler(IInvitationRepository invitationRepository, IUnitOfWork unitOfWork)
    {
        _invitationRepository = invitationRepository;
        _unitOfWork = unitOfWork;
    }

    public async ValueTask<Result> Handle(RevokeInvitationCommand request, CancellationToken cancellationToken = default)
    {
        var invitation = await _invitationRepository.GetById(request.InvitationId, cancellationToken);
        if (invitation == null)
            return Result.Failure(new NotFoundError("Invitation.NotFound", "Invitation not founded"));

        var revokeResult = invitation.Revoke();
        if (revokeResult.IsFailure)
            return revokeResult;

        await _unitOfWork.SaveEntitiesAsync(cancellationToken);

        return Result.Success();
    }
}
