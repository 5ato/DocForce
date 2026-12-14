using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.DTOs.Document;
using DocForce.Application.Interfaces.Services;
using DocForce.Domain.Common;
using DocForce.Domain.Common.Errors;
using DocForce.Domain.Documents;

namespace DocForce.Application.Features.Documents.Queries;

public record GetDocumentVersionsQuery(
    Guid DocumentId) : IRequest<Result<VersionDocumentTimelineDTO>>;

public class GetDocumentVersionsQueryHandler : IRequestHandler<GetDocumentVersionsQuery, Result<VersionDocumentTimelineDTO>>
{
    private readonly IReadDocumentService _readDocumentService;
    private readonly IDocumentRepository _documentRepository;

    public GetDocumentVersionsQueryHandler(IReadDocumentService readDocumentService, IDocumentRepository documentRepository)
    {
        _readDocumentService = readDocumentService;
        _documentRepository = documentRepository;
    }

    public async ValueTask<Result<VersionDocumentTimelineDTO>> Handle(GetDocumentVersionsQuery request, CancellationToken cancellationToken = default)
    {
        if (!await _documentRepository.ExistById(request.DocumentId, cancellationToken))
            return Result.Failure<VersionDocumentTimelineDTO>(new NotFoundError("Document.NotFound", "Document not founded"));

        var result = await _readDocumentService.GetAllVersionsFromDocument(request.DocumentId, cancellationToken);

        return result;
    }
}
