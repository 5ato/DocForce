using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.DTOs.Document;
using DocForce.Application.Interfaces.Services;
using DocForce.Domain.Common;
using DocForce.Domain.Common.Errors;
using DocForce.Domain.Documents;

namespace DocForce.Application.Features.Documents.Queries;

public record GetDocumentVersionQuery(
    Guid DocumentId,
    int Version) : IRequest<Result<VersionDocumentCheckpointDetailDTO>>;

public class GetDocumentVersionQueryHandler : IRequestHandler<GetDocumentVersionQuery, Result<VersionDocumentCheckpointDetailDTO>>
{
    private readonly IDocumentRepository _documentRepository;
    private readonly IReadDocumentService _readDocumentService;

    public GetDocumentVersionQueryHandler(IDocumentRepository documentRepository, IReadDocumentService readDocumentService)
    {
        _documentRepository = documentRepository;
        _readDocumentService = readDocumentService;
    }

    public async ValueTask<Result<VersionDocumentCheckpointDetailDTO>> Handle(
        GetDocumentVersionQuery request, CancellationToken cancellationToken = default)
    {
        if (!await _documentRepository.ExistVersionByDocumentId(request.DocumentId, request.Version, cancellationToken))
            return Result.Failure<VersionDocumentCheckpointDetailDTO>(new NotFoundError("VersionDocument.NotFound", "Version not founded"));

        return await _readDocumentService.GetVersionDocumentCheckpointDetail(
            request.DocumentId, request.Version, cancellationToken);
    }
}
