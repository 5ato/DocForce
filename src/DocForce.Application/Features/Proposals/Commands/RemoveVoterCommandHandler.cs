using DocForce.Application.Behaviors;
using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.Interfaces;
using DocForce.Domain.Common;
using DocForce.Domain.Common.Errors;
using DocForce.Domain.Communities;
using DocForce.Domain.Documents;
using DocForce.Domain.DomainServices;
using DocForce.Domain.Proposals;
using System.Data;

namespace DocForce.Application.Features.Proposals.Commands;

public record RemoveVoterCommand(
    Guid ProposalId,
    Guid VoterId) : IRequest<Result>, ITransaction
{
    IsolationLevel ITransaction.IsolationLevel => IsolationLevel.RepeatableRead;
}

public class RemoveVoterCommandHandler : IRequestHandler<RemoveVoterCommand, Result>
{
    private readonly IProposalRepository _proposalRepository;
    private readonly IDocumentRepository _documentRepository;
    private readonly ICommunityRepository _communityRepository;
    private readonly IApplyVersionManager _applyVersionManager;
    private readonly IUnitOfWork _unitOfWork;

    public RemoveVoterCommandHandler(
        IProposalRepository proposalRepository,
        IDocumentRepository documentRepository,
        ICommunityRepository communityRepository,
        IApplyVersionManager applyVersionManager,
        IUnitOfWork unitOfWork)
    {
        _proposalRepository = proposalRepository;
        _documentRepository = documentRepository;
        _communityRepository = communityRepository;
        _applyVersionManager = applyVersionManager;
        _unitOfWork = unitOfWork;
    }

    public async ValueTask<Result> Handle(RemoveVoterCommand request, CancellationToken cancellationToken = default)
    {
        var proposal = await _proposalRepository.GetProposalById(request.ProposalId, cancellationToken);
        if (proposal == null)
            return Result.Failure(new NotFoundError("Proposal.NotFound", "Proposal not founded"));

        var document = await _documentRepository.GetDocumentById(proposal.DocumentId, cancellationToken);
        if (document == null)
            return Result.Failure(new NotFoundError("Document.NotFound", "Document not founded"));

        var community = await _communityRepository.GetById(document.CommunityId, cancellationToken);
        if (community == null)
            return Result.Failure(new NotFoundError("Community.NotFound", "Community not founded"));

        var removeVoterResult = proposal.RemoveVoter(request.VoterId);
        if (removeVoterResult.IsFailure)
            return removeVoterResult;

        if (proposal.Status == ProposalStatus.Approved)
        {
            var applyResult = await _applyVersionManager.ApplyVersion(document, proposal, cancellationToken);
            if (applyResult.IsFailure)
                return applyResult;
        }

        await _unitOfWork.SaveEntitiesAsync(cancellationToken);

        return Result.Success();
    }
}
