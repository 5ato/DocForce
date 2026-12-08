using DocForce.Application.Behaviors;
using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.DTOs.Invitation;
using DocForce.Application.Interfaces;
using DocForce.Application.Interfaces.Services;
using DocForce.Domain.Common;
using DocForce.Domain.Common.Errors;
using DocForce.Domain.Communities;
using DocForce.Domain.Invitations;
using DocForce.Domain.Users;
using System.Data;

namespace DocForce.Application.Features.Invitations.Commands;

public record AcceptInvitationCommand(
    string Token,
    Guid UserId) : IRequest<Result>, ITransaction
{
    IsolationLevel ITransaction.IsolationLevel => IsolationLevel.RepeatableRead;
}

public class AcceptInvitationCommandHandler : IRequestHandler<AcceptInvitationCommand, Result>
{
    private readonly IInvitationRepository _invitationRepository;
    private readonly IInvitationLinkService _invitationLinkService;
    private readonly ICommunityRepository _communityRepository;
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;

    public AcceptInvitationCommandHandler(
        IInvitationRepository invitationRepository,
        IInvitationLinkService invitationLinkService,
        ICommunityRepository communityRepository,
        IUserRepository userRepository,
        IUnitOfWork unitOfWork)
    {
        _invitationRepository = invitationRepository;
        _invitationLinkService = invitationLinkService;
        _communityRepository = communityRepository;
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
    }

    public async ValueTask<Result> Handle(AcceptInvitationCommand request, CancellationToken cancellationToken = default)
    {
        if (!_invitationLinkService.TryParse(request.Token, out var invitationId))
            return Result.Failure<DetailInvitationDTO>(new BadRequestError("Invitation.Token", "Incorrect invitation token"));

        var invitation = await _invitationRepository.GetById(invitationId, cancellationToken);
        if (invitation == null)
            return Result.Failure(new NotFoundError("Invitation.NotFound", "Invitation not founded"));

        var community = await _communityRepository.GetById(invitation.CommunityId, cancellationToken);
        if (community == null)
            return Result.Failure(new NotFoundError("Community.NotFound", "Community not founded"));

        if (!await _userRepository.UserExistById(request.UserId, cancellationToken))
            return Result.Failure(new NotFoundError("User.NotFound", "User not founded"));

        var useResult = invitation.Use();
        if (useResult.IsFailure)
            return useResult;

        var addResult = community.AddMember(request.UserId, invitation.RoleId);
        if (addResult.IsFailure)
            return addResult;

        await _unitOfWork.SaveEntitiesAsync(cancellationToken);

        return Result.Success();
    }
}
