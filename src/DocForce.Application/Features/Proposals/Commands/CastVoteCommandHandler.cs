using DocForce.Application.Behaviors;
using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.Interfaces;
using DocForce.Domain.Common;
using DocForce.Domain.Common.Errors;
using DocForce.Domain.Documents;
using DocForce.Domain.DomainServices;
using DocForce.Domain.Proposals;
using DocForce.Domain.Users;
using System.Data;

namespace DocForce.Application.Features.Proposals.Commands;

public record CastVoteCommand(
    Guid ProposalId,
    Guid VoterId,
    VoteDecision Decision,
    string? Comment) : IRequest<Result>, ITransaction
{
    IsolationLevel ITransaction.IsolationLevel => IsolationLevel.RepeatableRead;
};

public class CastVoteCommandHandler : IRequestHandler<CastVoteCommand, Result>
{
    private readonly IProposalRepository _proposalRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IUserRepository _userRepository;
    private readonly IDocumentRepository _documentRepository;
    private readonly IApplyVersionManager _applyVersionManager;

    public CastVoteCommandHandler(
        IProposalRepository proposalRepository,
        IUnitOfWork unitOfWork,
        IUserRepository userRepository,
        IApplyVersionManager applyVersionManager,
        IDocumentRepository documentRepository)
    {
        _proposalRepository = proposalRepository;
        _unitOfWork = unitOfWork;
        _userRepository = userRepository;
        _applyVersionManager = applyVersionManager;
        _documentRepository = documentRepository;
    }

    public async ValueTask<Result> Handle(CastVoteCommand request, CancellationToken cancellationToken = default)
    {
        if (!await _userRepository.UserExistById(request.VoterId, cancellationToken))
            return Result.Failure(new NotFoundError("User.NotFound", "User not founded"));

        var proposal = await _proposalRepository.GetProposalById(request.ProposalId, cancellationToken);
        if (proposal == null)
            return Result.Failure(new NotFoundError("Proposal.NotFound", "Proposal not founded"));

        var voteResult = proposal.Vote(request.VoterId, request.Decision, request.Comment);
        if (voteResult.IsFailure)
            return voteResult;

        if (proposal.Status == ProposalStatus.Approved)
        {
            var document = await _documentRepository.GetDocumentById(proposal.DocumentId, cancellationToken);
            if (document == null)
                return Result.Failure(new NotFoundError("Document.NotFound", "Document not founded"));

            var applyResult = await _applyVersionManager.ApplyVersion(document, proposal, cancellationToken);
            if (applyResult.IsFailure)
                return applyResult;
        }

        await _unitOfWork.SaveEntitiesAsync(cancellationToken);

        return Result.Success();
    }
}
