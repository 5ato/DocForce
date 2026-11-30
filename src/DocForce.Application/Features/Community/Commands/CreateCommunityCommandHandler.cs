using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.Interfaces;
using DocForce.Application.Interfaces.Repositories;
using DocForce.Domain.Common;
using DocForce.Domain.Errors.Common;
using DocForce.Domain.Errors.Domain;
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
        var owner = await _userRepository.GetById(request.OwnerId, cancellationToken);
        if (owner == null)
            return Result.Failure(new NotFoundError("User.NotFound", "User not founded"));

        var countCommunities = await _communityRepository.GetCountCommunityPerUser(request.OwnerId, cancellationToken);
        if (countCommunities >= Constants.MaxCommunitiesPerUser)
            return Result.Failure(CommunityError.CommunitiesOverflow());

        var communityResult = Domain.Entities.Community.Create(request.Name, owner.Id);

        if (communityResult.IsFailure)
            return communityResult;

        var community = communityResult.Value;

        await _communityRepository.AddAsync(community, cancellationToken);
        await _unitOfWork.SaveEntitiesAsync(cancellationToken);

        return communityResult;
    }
}
