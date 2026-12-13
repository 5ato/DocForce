using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.Interfaces;
using DocForce.Domain.Common;
using DocForce.Domain.Common.Errors;
using DocForce.Domain.Communities;

namespace DocForce.Application.Features.Community.Commands;

public record ChangeCommunityCommand(
    Guid Id,
    string? Name) : IRequest<Result>;

public class ChangeCommunityCommandHandler : IRequestHandler<ChangeCommunityCommand, Result>
{
    private readonly ICommunityRepository _communityRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ChangeCommunityCommandHandler(
        ICommunityRepository communityRepository,
        IUnitOfWork unitOfWork)
    {
        _communityRepository = communityRepository;
        _unitOfWork = unitOfWork;
    }

    public async ValueTask<Result> Handle(ChangeCommunityCommand request, CancellationToken cancellationToken = default)
    {
        var community = await _communityRepository.GetById(request.Id, cancellationToken);
        if (community == null)
            return Result.Failure(new NotFoundError("Community.NotFound", "Community not found"));

        if (request.Name != null)
        {
            var changeNameResult = community.ChangeName(request.Name);
            if (changeNameResult.IsFailure)
                return changeNameResult;
        }

        await _unitOfWork.SaveEntitiesAsync(cancellationToken);

        return Result.Success();
    }
}
