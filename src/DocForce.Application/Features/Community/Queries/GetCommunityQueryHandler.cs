using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.DTOs.Community;
using DocForce.Application.Interfaces.Repositories;
using DocForce.Domain.Common;
using DocForce.Domain.Errors.Common;

namespace DocForce.Application.Features.Community.Queries;

public record GetCommunityQuery(
    Guid CommunityId,
    Guid UserId) : IRequest<Result<CommunityDTO>>;

internal class GetCommunityQueryHandler : IRequestHandler<GetCommunityQuery, Result<CommunityDTO>>
{
    private readonly ICommunityRepository _communityRepository;
    
    public GetCommunityQueryHandler(ICommunityRepository communityRepository)
    {
        _communityRepository = communityRepository;
    }

    public async ValueTask<Result<CommunityDTO>> Handle(GetCommunityQuery request, CancellationToken cancellationToken = default)
    {
        var community = await _communityRepository.GetById(request.CommunityId, cancellationToken);

        if (community == null)
            return Result.Failure<CommunityDTO>(new NotFoundError("Community.NotFound", "Community not founded"));

        return new CommunityDTO(community.Id, community.Name, community.OwnerId);
    }
}
