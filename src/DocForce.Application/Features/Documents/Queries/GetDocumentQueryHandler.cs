using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.DTOs;
using DocForce.Application.Interfaces.Services;
using DocForce.Domain.Common;
using DocForce.Domain.Common.Errors;

namespace DocForce.Application.Features.Documents.Queries;

public record GetDocumentQuery(
    Guid DocumentId,
    Guid UserId) : IRequest<Result<DocumentDetailDTO>>;

public class GetDocumentQueryHandler : IRequestHandler<GetDocumentQuery, Result<DocumentDetailDTO>>
{
    private readonly IReadDocumentService _documentService;

    public GetDocumentQueryHandler(IReadDocumentService documentService)
    {
        _documentService = documentService;
    }

    public async ValueTask<Result<DocumentDetailDTO>> Handle(GetDocumentQuery request, CancellationToken cancellationToken = default)
    {
        var result = await _documentService.GetDocumentById(
            request.DocumentId, request.UserId, cancellationToken);

        if (result == null)
            return Result.Failure<DocumentDetailDTO>(new NotFoundError("Document.NotFound", "Document not founded"));

        return result;
    }
}
