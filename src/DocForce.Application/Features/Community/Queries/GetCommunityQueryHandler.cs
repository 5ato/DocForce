using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.DTOs.Community;
using DocForce.Application.Interfaces.Services;
using DocForce.Domain.Common;
using DocForce.Domain.Common.Errors;

namespace DocForce.Application.Features.Community.Queries;

public record GetCommunityQuery(
    Guid CommunityId,
    Guid UserId) : IRequest<Result<MyCommunityDetailDTO>>;

internal class GetCommunityQueryHandler : IRequestHandler<GetCommunityQuery, Result<MyCommunityDetailDTO>>
{
    private readonly IReadCommunityService _readCommunityService;
    
    public GetCommunityQueryHandler(IReadCommunityService readCommunityService)
    {
        _readCommunityService = readCommunityService;
    }

    public async ValueTask<Result<MyCommunityDetailDTO>> Handle(GetCommunityQuery request, CancellationToken cancellationToken = default)
    {
        var community = await _readCommunityService.GetMyDetailCommunityById(request.CommunityId, request.UserId, cancellationToken);

        if (community == null)
            return Result.Failure<MyCommunityDetailDTO>(new NotFoundError("Community.NotFound", "Community not founded"));

        return community;
    }
}
