using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.Interfaces;
using DocForce.Domain.Common;
using DocForce.Domain.Common.Errors;
using DocForce.Domain.Proposals;

namespace DocForce.Application.Features.Proposals.Commands;

public record WithdrawCommand(
    Guid ProposalId,
    Guid AuthorId) : IRequest<Result>;

internal class WithdrawCommandHandler : IRequestHandler<WithdrawCommand, Result>
{
    private readonly IProposalRepository _proposalRepository;
    private readonly IUnitOfWork _unitOfWork;

    public WithdrawCommandHandler(IProposalRepository proposalRepository, IUnitOfWork unitOfWork)
    {
        _proposalRepository = proposalRepository;
        _unitOfWork = unitOfWork;
    }

    public async ValueTask<Result> Handle(WithdrawCommand request, CancellationToken cancellationToken = default)
    {
        var proposal = await _proposalRepository.GetProposalById(request.ProposalId, cancellationToken);
        if (proposal == null)
            return Result.Failure(new NotFoundError("Proposal.NotFound", "Proposal not founded"));

        var withdrawResult = proposal.Withdraw(proposal.AuthorId);
        if (withdrawResult.IsFailure)
            return withdrawResult;

        await _unitOfWork.SaveEntitiesAsync(cancellationToken);

        return Result.Success();
    }
}
