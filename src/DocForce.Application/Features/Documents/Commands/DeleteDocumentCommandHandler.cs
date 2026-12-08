using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.DTOs.Document;
using DocForce.Application.Interfaces;
using DocForce.Domain.Common;
using DocForce.Domain.Common.Errors;
using DocForce.Domain.Documents;

namespace DocForce.Application.Features.Documents.Commands;

public record DeleteDocumentCommand(
    Guid DocumentId) : IRequest<Result>;

public class DeleteDocumentCommandHandler : IRequestHandler<DeleteDocumentCommand, Result>
{
    private readonly IDocumentRepository _documentRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteDocumentCommandHandler(IDocumentRepository documentRepository, IUnitOfWork unitOfWork)
    {
        _documentRepository = documentRepository;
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

        await _unitOfWork.SaveEntitiesAsync(cancellationToken);

        return Result.Success();
    }
}
