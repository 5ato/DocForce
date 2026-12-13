using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.Interfaces;
using DocForce.Domain.Common;
using DocForce.Domain.Common.Errors;
using DocForce.Domain.Documents;
using DocForce.Domain.Proposals;

namespace DocForce.Application.Features.Documents.Commands;

public record DeleteDocumentCommand(
    Guid DocumentId) : IRequest<Result>;

public class DeleteDocumentCommandHandler : IRequestHandler<DeleteDocumentCommand, Result>
{
    private readonly IDocumentRepository _documentRepository;
    private readonly IProposalRepository _proposalRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteDocumentCommandHandler(
        IDocumentRepository documentRepository, 
        IProposalRepository proposalRepository,
        IUnitOfWork unitOfWork)
    {
        _documentRepository = documentRepository;
        _proposalRepository = proposalRepository;
        _unitOfWork = unitOfWork;
    }

    public async ValueTask<Result> Handle(DeleteDocumentCommand request, CancellationToken cancellationToken = default)
    {
        var document = await _documentRepository.GetDocumentById(request.DocumentId, cancellationToken);
        if (document == null)
            return Result.Failure(new NotFoundError("Document.NotFound", "Document not founded"));

        var deleteResult = document.Delete();
        if (deleteResult.IsFailure)
            return deleteResult;

        var proposals = await _proposalRepository.ListOpenByDocument(document.Id, cancellationToken);
        foreach (var proposal in proposals)
        {
            proposal.MarkOutdated();
        }

        await _unitOfWork.SaveEntitiesAsync(cancellationToken);

        return Result.Success();
    }
}
