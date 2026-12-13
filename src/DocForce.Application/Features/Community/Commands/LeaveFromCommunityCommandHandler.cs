using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.Interfaces;
using DocForce.Domain.Common;
using DocForce.Domain.Common.Errors;
using DocForce.Domain.Communities;
using DocForce.Domain.Documents;
using DocForce.Domain.DomainServices;
using DocForce.Domain.Proposals;

namespace DocForce.Application.Features.Community.Commands;

public record LeaveFromCommunityCommand(
    Guid CommunityId,
    Guid UserId) : IRequest<Result>;

public class LeaveFromCommunityCommandHandler : IRequestHandler<LeaveFromCommunityCommand, Result>
{
    private readonly ICommunityRepository _communityRepository;
    private readonly IDocumentRepository _documentRepository;
    private readonly IProposalRepository _proposalRepository;
    private readonly IApplyVersionManager _applyVersionManager;
    private readonly IUnitOfWork _unitOfWork;

    public LeaveFromCommunityCommandHandler(
        ICommunityRepository communityRepository, 
        IDocumentRepository documentRepository,
        IProposalRepository proposalRepository,
        IApplyVersionManager applyVersionManager,
        IUnitOfWork unitOfWork)
    {
        _documentRepository = documentRepository;
        _proposalRepository = proposalRepository;
        _applyVersionManager = applyVersionManager;
        _communityRepository = communityRepository;
        _unitOfWork = unitOfWork;
    }

    public async ValueTask<Result> Handle(LeaveFromCommunityCommand request, CancellationToken cancellationToken = default)
    {
        var community = await _communityRepository.GetById(request.CommunityId, cancellationToken);
        if (community == null)
            return Result.Failure(new NotFoundError("Community.NotFound", "Community not founded"));

        var excludeResult = community.LeaveFromCommunity(request.UserId);
        if (excludeResult.IsFailure)
            return excludeResult;

        var proposals = await _proposalRepository.ListOpenByVoter(request.UserId, cancellationToken);
        foreach (var proposal in proposals)
        {
            var removeResult = proposal.RemoveVoter(request.UserId);
            if (removeResult.IsFailure)
                continue; // защита если каким то образом мы запросили Decision != Pending или Status != Open

            if (proposal.Status == ProposalStatus.Approved)
            {
                var document = await _documentRepository.GetDocumentById(proposal.DocumentId, cancellationToken);
                if (document == null)
                    return Result.Failure(new NotFoundError("Document.NotFound", "Document not founded")); // такого не может быть

                var applyResult = await _applyVersionManager.ApplyVersion(document, proposal, cancellationToken);
                if (applyResult.IsFailure)
                    return applyResult;
            }
        }

        await _unitOfWork.SaveEntitiesAsync(cancellationToken);

        return Result.Success();
    }
}
