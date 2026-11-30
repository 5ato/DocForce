using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.Interfaces.Repositories;
using DocForce.Domain.Common;
using DocForce.Domain.Errors.Common;

namespace DocForce.Application.Features.Community.Commands;

public record ChangeCommunityCommand(
    Guid Id,
    string? Name) : IRequest<Result>;

public class ChangeCommunityCommandHandler : IRequestHandler<ChangeCommunityCommand, Result>
{
    private readonly ICommunityRepository _communityRepository;

    public ChangeCommunityCommandHandler(ICommunityRepository communityRepository)
    {
        _communityRepository = communityRepository;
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

        return Result.Success();
    }
}
