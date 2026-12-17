using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.DTOs;
using DocForce.Application.Interfaces.Services;
using DocForce.Domain.Common;
using DocForce.Domain.Common.Errors;
using DocForce.Domain.Documents;

namespace DocForce.Application.Features.Documents.Queries;

public record GetDocumentVersionQuery(
    Guid DocumentId,
    int Version) : IRequest<Result<VersionDetailDTO>>;

public class GetDocumentVersionQueryHandler : IRequestHandler<GetDocumentVersionQuery, Result<VersionDetailDTO>>
{
    private readonly IDocumentRepository _documentRepository;
    private readonly IReadDocumentService _readDocumentService;

    public GetDocumentVersionQueryHandler(IDocumentRepository documentRepository, IReadDocumentService readDocumentService)
    {
        _documentRepository = documentRepository;
        _readDocumentService = readDocumentService;
    }

    public async ValueTask<Result<VersionDetailDTO>> Handle(
        GetDocumentVersionQuery request, CancellationToken cancellationToken = default)
    {
        if (!await _documentRepository.ExistVersionByDocumentId(request.DocumentId, request.Version, cancellationToken))
            return Result.Failure<VersionDetailDTO>(new NotFoundError("VersionDocument.NotFound", "Version not founded"));

        var result = await _readDocumentService.GetVersionDocumentCheckpointDetail(
            request.DocumentId, request.Version, cancellationToken);

        if (result == null)
            return Result.Failure<VersionDetailDTO>(new NotFoundError("VersionDocument.NotFound", "Version not founded"));

        return result;
    }
}
