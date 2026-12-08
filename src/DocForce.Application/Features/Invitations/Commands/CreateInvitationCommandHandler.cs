using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.DTOs.Invitation;
using DocForce.Application.Interfaces;
using DocForce.Application.Interfaces.Services;
using DocForce.Domain.Common;
using DocForce.Domain.Common.Errors;
using DocForce.Domain.Communities;
using DocForce.Domain.Invitations;

namespace DocForce.Application.Features.Invitations.Commands;

public record CreateInvitationCommand(
    Guid CommunityId,
    Guid RoleId,
    DateTime? ExpiresAt,
    int? MaxUses,
    Guid CreatedBy) : IRequest<Result<InvitationTokenResponse>>;

public class CreateInvitationCommandHandler : IRequestHandler<CreateInvitationCommand, Result<InvitationTokenResponse>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IInvitationRepository _invitationRepository;
    private readonly IInvitationLinkService _invitationLinkService;
    private readonly ICommunityRepository _communityRepository;

    public CreateInvitationCommandHandler(
        IUnitOfWork unitOfWork, 
        IInvitationRepository invitationRepository, 
        IInvitationLinkService invitationLinkService,
        ICommunityRepository communityRepository)
    {
        _unitOfWork = unitOfWork;
        _invitationRepository = invitationRepository;
        _invitationLinkService = invitationLinkService;
        _communityRepository = communityRepository;
    }

    public async ValueTask<Result<InvitationTokenResponse>> Handle(CreateInvitationCommand request, CancellationToken cancellationToken = default)
    {
        var community = await _communityRepository.ExistById(request.CommunityId, cancellationToken);
        if (!community)
            return Result.Failure<InvitationTokenResponse>(new NotFoundError("Community.NotFound", "Community not founded"));

        var role = await _communityRepository.ExistRoleInCommunity(request.RoleId, request.CommunityId, cancellationToken);
        if (!role)
            return Result.Failure<InvitationTokenResponse>(new NotFoundError("Role.NotFound", "Role not founded"));

        var invitationResult = Invitation.Create(
            request.CommunityId, request.RoleId, request.ExpiresAt, request.MaxUses, request.CreatedBy);
        if (invitationResult.IsFailure)
            return Result.Failure<InvitationTokenResponse>(invitationResult.Error!);

        var invitation = invitationResult.Value;

        await _invitationRepository.AddAsync(invitation, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var token = _invitationLinkService.CreateToken(invitation.Id);

        return new InvitationTokenResponse(token); // TODO: нужно вместо токена сразу возвращать ссылку
    }
}
