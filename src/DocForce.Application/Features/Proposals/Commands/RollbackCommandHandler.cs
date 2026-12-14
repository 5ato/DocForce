using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.Interfaces;
using DocForce.Domain.Common;
using DocForce.Domain.Common.Errors;
using DocForce.Domain.Communities;
using DocForce.Domain.Documents;
using DocForce.Domain.DomainServices;
using DocForce.Domain.Proposals;
using DocForce.Domain.Users;

namespace DocForce.Application.Features.Proposals.Commands;

public record RollbackCommand(
    Guid DocumentId,
    Guid TargetVersionId,
    Guid AuthorId,
    DateTime ExpiresAt,
    string? Description) : IRequest<Result<Guid>>;

public class RollbackCommandHandler : IRequestHandler<RollbackCommand, Result<Guid>>
{
    private readonly IDocumentRepository _documentRepository;
    private readonly IUserRepository _userRepository;
    private readonly ICommunityRepository _communityRepository;
    private readonly IApplyVersionManager _applyVersionManager;
    private readonly IProposalRepository _proposalRepository;
    private readonly IUnitOfWork _unitOfWork;
    
    public RollbackCommandHandler(
        IDocumentRepository documentRepository,
        IUserRepository userRepository,
        ICommunityRepository communityRepository,
        IApplyVersionManager applyVersionManager,
        IProposalRepository proposalRepository,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _communityRepository = communityRepository;
        _applyVersionManager = applyVersionManager;
        _proposalRepository = proposalRepository;
        _documentRepository = documentRepository;
        _unitOfWork = unitOfWork;
    }

    public async ValueTask<Result<Guid>> Handle(RollbackCommand request, CancellationToken cancellationToken = default)
    {
        if (!await _userRepository.UserExistById(request.AuthorId, cancellationToken))
            return Result.Failure<Guid>(new NotFoundError("User.NotFound", "Users not founded"));

        var document = await _documentRepository.GetDocumentById(request.DocumentId, cancellationToken);
        if (document == null)
            return Result.Failure<Guid>(new NotFoundError("Document.NotFound", "Document not founded"));

        var canVote = await _communityRepository.GetMemberCanVote(document.CommunityId, cancellationToken);

        var targetVersion = await _documentRepository.GetVersionDocumntById(request.TargetVersionId, cancellationToken);
        if (targetVersion == null || targetVersion.DocumentId != document.Id)
            return Result.Failure<Guid>(new NotFoundError("Version.NotFound", "Version not founded"));

        var current = await _documentRepository.GetVersionDocumntById(document.CurrentVersionId!.Value, cancellationToken);
        if (current is null)
            return Result.Failure<Guid>(new NotFoundError("Version.NotFound", "Version not founded"));

        if (targetVersion.Id == current.Id || (targetVersion.Title == current.Title && targetVersion.Content == current.Content))
            return Result.Failure<Guid>(ProposalError.NoChanges());

        var newProposalResult = Proposal.Create(
            document.Id,
            document.CurrentVersionId.Value,
            request.AuthorId,
            targetVersion.Title,
            targetVersion.Content,
            request.ExpiresAt,
            [.. canVote.Select(v => v.UserId)],
            request.Description);
        if (newProposalResult.IsFailure)
            return Result.Failure<Guid>(newProposalResult.Error!);

        var proposal = newProposalResult.Value;

        if (proposal.Status == ProposalStatus.Approved)
        {
            var applyResult = await _applyVersionManager.ApplyVersion(document, proposal, cancellationToken);
            if (applyResult.IsFailure)
                return Result.Failure<Guid>(applyResult.Error!);
        }

        await _proposalRepository.AddAsync(proposal, cancellationToken);
        await _unitOfWork.SaveEntitiesAsync(cancellationToken);

        return Result.Success(proposal.Id);
    }
}
