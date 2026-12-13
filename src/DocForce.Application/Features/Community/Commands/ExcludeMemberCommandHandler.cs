using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.Interfaces;
using DocForce.Domain.Common;
using DocForce.Domain.Common.Errors;
using DocForce.Domain.Communities;
using DocForce.Domain.Documents;
using DocForce.Domain.DomainServices;
using DocForce.Domain.Proposals;

namespace DocForce.Application.Features.Community.Commands;

public record ExcludeMemberCommand(
    Guid CommunityId,
    Guid MemberId) : IRequest<Result>;

public class ExcludeMemberCommandHandler : IRequestHandler<ExcludeMemberCommand, Result>
{
    private readonly ICommunityRepository _communityRepository;
    private readonly IDocumentRepository _documentRepository;
    private readonly IProposalRepository _proposalRepository;
    private readonly IApplyVersionManager _applyVersionManager;
    private readonly IUnitOfWork _unitOfWork;

    public ExcludeMemberCommandHandler(
        ICommunityRepository communityRepository,
        IProposalRepository proposalRepository,
        IApplyVersionManager applyVersionManager,
        IDocumentRepository documentRepository,
        IUnitOfWork unitOfWork)
    {
        _communityRepository = communityRepository;
        _proposalRepository = proposalRepository;
        _applyVersionManager = applyVersionManager;
        _documentRepository = documentRepository;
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

        var userId = community.Members.FirstOrDefault(m => m.Id == request.MemberId)!.UserId; // не может быть null

        var proposals = await _proposalRepository.ListOpenByVoter(userId, cancellationToken);
        foreach (var proposal in proposals)
        {
            var removeResult = proposal.RemoveVoter(userId);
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
