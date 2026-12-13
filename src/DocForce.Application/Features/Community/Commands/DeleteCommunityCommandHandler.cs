using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.Interfaces;
using DocForce.Domain.Common;
using DocForce.Domain.Common.Errors;
using DocForce.Domain.Communities;
using DocForce.Domain.Users;

namespace DocForce.Application.Features.Community.Commands;

public record DeleteCommunityCommand(
    Guid CommunityId,
    Guid OwnerId) : IRequest<Result>;

public class DeleteCommunityCommandHandler : IRequestHandler<DeleteCommunityCommand, Result>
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
        var owner = await _userRepository.UserExistById(request.OwnerId, cancellationToken);
        if (!owner)
            return Result.Failure(new NotFoundError("User.NotFound", "User not found"));

        if (await _communityRepository.HasAnyDocument(request.CommunityId, cancellationToken))
            return Result.Failure(new ConflictError("Community.Documents.Conflict", "In community already has documents"));

        var community = await _communityRepository.GetById(request.CommunityId, cancellationToken);
        if (community == null)
            return Result.Failure(new NotFoundError("Community.NotFound", "Community not found"));

        if (community.OwnerId != request.OwnerId)
            return Result.Failure(new UnauthorizedError("Community.Delete", "You cannot delete this community"));

        await _communityRepository.DeleteAsync(community, cancellationToken);
        await _unitOfWork.SaveEntitiesAsync(cancellationToken);

        return Result.Success();
    }
}
