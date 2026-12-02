using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.Interfaces;
using DocForce.Application.Interfaces.Repositories;
using DocForce.Domain.Common;
using DocForce.Domain.Errors.Common;

namespace DocForce.Application.Features.Community.Commands;

public record DeleteCommunityCommand(
    Guid CommunityId,
    Guid OwnerId) : IRequest<Result>;

internal class DeleteCommunityCommandHandler : IRequestHandler<DeleteCommunityCommand, Result>
{
    private readonly ICommunityRepository _communityRepository;
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteCommunityCommandHandler(
        IUserRepository userRepository,
        ICommunityRepository communityRepository,
        IUnitOfWork unitOfWork)
    {
        _communityRepository = communityRepository;
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
    }

    public async ValueTask<Result> Handle(DeleteCommunityCommand request, CancellationToken cancellationToken = default)
    {
        var owner = await _userRepository.GetById(request.OwnerId, cancellationToken);
        if (owner == null)
            return Result.Failure(new NotFoundError("User.NotFound", "User not found"));

        var community = await _communityRepository.GetById(request.CommunityId, cancellationToken);
        if (community == null)
            return Result.Failure(new NotFoundError("Community.NotFound", "Community not found"));

        await _communityRepository.DeleteAsync(community, cancellationToken);
        await _unitOfWork.SaveEntitiesAsync(cancellationToken);

        return Result.Success();
    }
}
