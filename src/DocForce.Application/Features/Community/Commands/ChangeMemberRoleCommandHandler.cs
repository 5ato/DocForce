using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.Interfaces;
using DocForce.Domain.Common;
using DocForce.Domain.Common.Errors;
using DocForce.Domain.Communities;

namespace DocForce.Application.Features.Community.Commands;

public record ChangeMemberRoleCommand(
    Guid CommunityId,
    Guid MemberId,
    Guid NewRoleId) : IRequest<Result>;

public class ChangeMemberRoleCommandHandler : IRequestHandler<ChangeMemberRoleCommand, Result>
{
    private readonly ICommunityRepository _communityRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ChangeMemberRoleCommandHandler(ICommunityRepository communityRepository, IUnitOfWork unitOfWork)
    {
        _communityRepository = communityRepository;
        _unitOfWork = unitOfWork;
    }

    public async ValueTask<Result> Handle(ChangeMemberRoleCommand request, CancellationToken cancellationToken = default)
    {
        var community = await _communityRepository.GetById(request.CommunityId, cancellationToken);
        if (community == null)
            return Result.Failure(new NotFoundError("Community.NotFound", "Community not founded"));

        var role = community.Roles.FirstOrDefault(r => r.Id == request.NewRoleId);
        if (role == null)
            return Result.Failure(new NotFoundError("Role.NotFound", "Role not founded"));

        var changeMemberRoleResult = community.ChangeMemberRole(request.NewRoleId, request.MemberId);
        if (changeMemberRoleResult.IsFailure)
            return changeMemberRoleResult;

        await _unitOfWork.SaveEntitiesAsync(cancellationToken);

        return Result.Success();
    }
}
