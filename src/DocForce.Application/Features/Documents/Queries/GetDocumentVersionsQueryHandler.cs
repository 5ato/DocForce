using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.DTOs;
using DocForce.Application.Interfaces.Services;
using DocForce.Domain.Common;
using DocForce.Domain.Common.Errors;
using DocForce.Domain.Documents;

namespace DocForce.Application.Features.Documents.Queries;

public record GetDocumentVersionsQuery(
    Guid DocumentId) : IRequest<Result<VersionTimelineDTO>>;

public class GetDocumentVersionsQueryHandler : IRequestHandler<GetDocumentVersionsQuery, Result<VersionTimelineDTO>>
{
    private readonly IReadDocumentService _readDocumentService;

    public GetDocumentVersionsQueryHandler(IReadDocumentService readDocumentService)
    {
        _readDocumentService = readDocumentService;
    }

    public async ValueTask<Result<VersionTimelineDTO>> Handle(GetDocumentVersionsQuery request, CancellationToken cancellationToken = default)
    {
        var result = await _readDocumentService.GetAllVersionsFromDocument(request.DocumentId, cancellationToken);

        if (result == null)
            return Result.Failure<VersionTimelineDTO>(new NotFoundError("Version.NotFounded", "Document versions not founded"));

        return result;
    }
}
