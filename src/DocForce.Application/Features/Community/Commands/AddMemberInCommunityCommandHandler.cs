using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.Interfaces;
using DocForce.Application.Interfaces.Repositories;
using DocForce.Domain.Common;
using DocForce.Domain.Errors.Common;

namespace DocForce.Application.Features.Community.Commands;

public record AddMemberInCommunityCommand(
    Guid UserId,
    Guid CommunityId) : IRequest<Result>;

public class AddMemberInCommunityCommandHandler : IRequestHandler<AddMemberInCommunityCommand, Result>
{
    private readonly ICommunityRepository _communityRepository;
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;

    public AddMemberInCommunityCommandHandler(
        ICommunityRepository communityRepository, 
        IUnitOfWork unitOfWork,
        IUserRepository userRepository)
    {
        _communityRepository = communityRepository;
        _unitOfWork = unitOfWork;
        _userRepository = userRepository;
    }

    public async ValueTask<Result> Handle(AddMemberInCommunityCommand request, CancellationToken cancellationToken = default)
    {
        var community = await _communityRepository.GetById(request.CommunityId, cancellationToken);
        if (community == null)
            return Result.Failure(new NotFoundError("Community.NotFound", ""));

        var user = await _userRepository.ExistById(request.UserId, cancellationToken);
        if (!user)
            return Result.Failure(new NotFoundError("User.NotFound", ""));

        var addMemberResult = community.AddMember(request.UserId);
        if (addMemberResult.IsFailure)
            return addMemberResult;

        await _unitOfWork.SaveEntitiesAsync(cancellationToken);

        return Result.Success(addMemberResult);
    }
}
