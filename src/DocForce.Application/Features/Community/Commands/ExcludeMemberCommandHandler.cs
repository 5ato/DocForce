using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.Interfaces;
using DocForce.Domain.Common;
using DocForce.Domain.Common.Errors;
using DocForce.Domain.Communities;

namespace DocForce.Application.Features.Community.Commands;

public record ExcludeMemberCommand(
    Guid CommunityId,
    Guid MemberId) : IRequest<Result>;

public class ExcludeMemberCommandHandler : IRequestHandler<ExcludeMemberCommand, Result>
{
    private readonly ICommunityRepository _communityRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ExcludeMemberCommandHandler(ICommunityRepository communityRepository, IUnitOfWork unitOfWork)
    {
        _communityRepository = communityRepository;
        _unitOfWork = unitOfWork;
    }

    public async ValueTask<Result> Handle(ExcludeMemberCommand request, CancellationToken cancellationToken = default)
    {
        var community = await _communityRepository.GetById(request.CommunityId, cancellationToken);
        if (community == null)
            return Result.Failure(new NotFoundError("Community.NotFound", "Community not founded"));

        var excludeResult = community.ExcludeMember(request.MemberId);
        if (excludeResult.IsFailure)
            return excludeResult;

        await _unitOfWork.SaveEntitiesAsync(cancellationToken);

        return Result.Success();
    }
}
