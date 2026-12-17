using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.DTOs;
using DocForce.Application.Interfaces.Services;
using DocForce.Domain.Common;
using DocForce.Domain.Common.Errors;

namespace DocForce.Application.Features.Proposals.Queries;

public record GetProposalQuery(
    Guid UserId,
    Guid ProposalId) : IRequest<Result<ProposalDetailDTO>>;

public class GetProposalQueryHandler : IRequestHandler<GetProposalQuery, Result<ProposalDetailDTO>>
{
    private readonly IReadProposalService _readProposalService;

    public GetProposalQueryHandler(IReadProposalService readProposalService)
    {
        _readProposalService = readProposalService;
    }

    public async ValueTask<Result<ProposalDetailDTO>> Handle(GetProposalQuery request, CancellationToken cancellationToken = default)
    {
        var result = await _readProposalService.GetProposalById(request.ProposalId, request.UserId, cancellationToken);

        if (result == null)
            return Result.Failure<ProposalDetailDTO>(new NotFoundError("Proposal.NotFound", "Proposal not founded"));

        return result;
    }
}