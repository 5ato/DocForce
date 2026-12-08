using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.Interfaces;
using DocForce.Domain.Common;
using DocForce.Domain.Common.Errors;
using DocForce.Domain.Communities;
using DocForce.Domain.Users;
using DocForce.Share;

namespace DocForce.Application.Features.Community.Commands;

public record CreateCommunityCommand(
    string Name,
    Guid OwnerId) : IRequest<Result>;

public class CreateCommunityCommandHandler : IRequestHandler<CreateCommunityCommand, Result>
{
    private readonly ICommunityRepository _communityRepository;
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CreateCommunityCommandHandler(
        ICommunityRepository communityRepository,
        IUserRepository userRepository,
        IUnitOfWork unitOfWork)
    {
        _communityRepository = communityRepository;
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
    }

    public async ValueTask<Result> Handle(CreateCommunityCommand request, CancellationToken cancellationToken = default)
    {
        var owner = await _userRepository.UserExistById(request.OwnerId, cancellationToken);
        if (!owner)
            return Result.Failure(new NotFoundError("User.NotFound", "User not founded"));

        var countCommunities = await _communityRepository.GetCountCommunityPerUser(request.OwnerId, cancellationToken);
        if (countCommunities >= Constants.MaxCommunitiesPerUser)
            return Result.Failure(CommunityError.CommunitiesOverflow());

        var communityResult = Domain.Communities.Community.Create(request.Name, request.OwnerId);

        if (communityResult.IsFailure)
            return communityResult;

        var community = communityResult.Value;

        await _communityRepository.AddAsync(community, cancellationToken);
        await _unitOfWork.SaveEntitiesAsync(cancellationToken);

        return communityResult;
    }
}
