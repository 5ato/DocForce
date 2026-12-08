using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.DTOs.Community;
using DocForce.Application.Interfaces.Services;
using DocForce.Domain.Common;
using DocForce.Domain.Common.Errors;

namespace DocForce.Application.Features.Community.Queries;

public record GetCommunityQuery(
    Guid CommunityId,
    Guid UserId) : IRequest<Result<CommunityDTO>>;

internal class GetCommunityQueryHandler : IRequestHandler<GetCommunityQuery, Result<CommunityDTO>>
{
    private readonly IReadCommunityService _readCommunityService;
    
    public GetCommunityQueryHandler(IReadCommunityService readCommunityService)
    {
        _readCommunityService = readCommunityService;
    }

    public async ValueTask<Result<CommunityDTO>> Handle(GetCommunityQuery request, CancellationToken cancellationToken = default)
    {
        var community = await _readCommunityService.GetById(request.CommunityId, cancellationToken);

        if (community == null)
            return Result.Failure<CommunityDTO>(new NotFoundError("Community.NotFound", "Community not founded"));

        return community;
    }
}
