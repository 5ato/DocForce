using DocForce.Application.Behaviors;
using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.Interfaces;
using DocForce.Domain.Common;
using DocForce.Domain.Common.Errors;
using DocForce.Domain.Communities;
using DocForce.Domain.Documents;
using DocForce.Domain.DomainServices;
using DocForce.Domain.Proposals;
using DocForce.Domain.Users;
using System.Data;

namespace DocForce.Application.Features.Proposals.Commands;

public record CreateProposalCommand(
    Guid DocumentId,
    Guid AuthorId,
    Guid BaseVersionId,
    string Title,
    string Content,
    DateTime ExpiresAt,
    string? Description) : IRequest<Result>, ITransaction
{
    IsolationLevel ITransaction.IsolationLevel => IsolationLevel.RepeatableRead;
}

public class CreateProposalCommandHandler : IRequestHandler<CreateProposalCommand, Result>
{
    private readonly IProposalRepository _proposalRepository;
    private readonly IDocumentRepository _documentRepository;
    private readonly ICommunityRepository _communityRepository;
    private readonly IUserRepository _userRepository;
    private readonly IApplyVersionManager _applyVersionManager;
    private readonly IUnitOfWork _unitOfWork;

    public CreateProposalCommandHandler(
        IProposalRepository proposalRepository, 
        IDocumentRepository documentRepository,
        ICommunityRepository communityRepository,
        IUserRepository userRepository,
        IApplyVersionManager applyVersionManager,
        IUnitOfWork unitOfWork)
    {
        _proposalRepository = proposalRepository;
        _documentRepository = documentRepository;
        _communityRepository = communityRepository;
        _userRepository = userRepository;
        _applyVersionManager = applyVersionManager;
        _unitOfWork = unitOfWork;
    }

    public async ValueTask<Result> Handle(CreateProposalCommand request, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.UserExistById(request.AuthorId, cancellationToken);
        if (!user)
            return Result.Failure(new NotFoundError("User.NotFound", "User not founded"));

        var document = await _documentRepository.GetDocumentById(request.DocumentId, cancellationToken);
        if (document == null)
            return Result.Failure(new NotFoundError("Document.NotFound", "Document not founded"));

        if (document.CurrentVersionId != request.BaseVersionId)
            return Result.Failure(new ConflictError("Document.BaseVersion", "BaseVersionId not equals CurrentVersionId"));

        var canVote = await _communityRepository.GetMemberCanVote(document.CommunityId, cancellationToken);

        var baseVersion = await _documentRepository.GetVersionDocumntById(request.BaseVersionId, cancellationToken);
        if (baseVersion == null)
            return Result.Failure(new NotFoundError("Version.NotFound", "Version not founded"));

        if (baseVersion.Title == request.Title.Trim() && baseVersion.Content == request.Content)
            return Result.Failure(ProposalError.NoChanges());

        var newProposalResult = Proposal.Create(
            request.DocumentId,
            request.BaseVersionId,
            request.AuthorId,
            request.Title,
            request.Content,
            request.ExpiresAt,
            [.. canVote.Select(v => v.UserId)],
            request.Description);
        if (newProposalResult.IsFailure)
            return newProposalResult;

        var proposal = newProposalResult.Value;

        if (proposal.Status == ProposalStatus.Approved)
        {
            var applyResult = await _applyVersionManager.ApplyVersion(document, proposal, cancellationToken);
            if (applyResult.IsFailure)
                return applyResult;
        }

        await _proposalRepository.AddAsync(proposal, cancellationToken);
        await _unitOfWork.SaveEntitiesAsync(cancellationToken);

        return Result.Success();
    }
}
