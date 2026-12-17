using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.DTOs;
using DocForce.Application.Interfaces.Services;
using DocForce.Domain.Common;
using DocForce.Domain.Common.Errors;

namespace DocForce.Application.Features.Documents.Queries;

public record GetDocumentBySlugQuery(
    Guid CommunityId,
    Guid UserId,
    string Slug) : IRequest<Result<DocumentDetailDTO>>;

public class GetDocumentBySlugQueryHandler : IRequestHandler<GetDocumentBySlugQuery, Result<DocumentDetailDTO>>
{
    private readonly IReadDocumentService _readDocumentService;

    public GetDocumentBySlugQueryHandler(IReadDocumentService readDocumentService)
    {
        _readDocumentService = readDocumentService;
    }

    public async ValueTask<Result<DocumentDetailDTO>> Handle(GetDocumentBySlugQuery request, CancellationToken cancellationToken = default)
    {
        var document = await _readDocumentService.GetDocumentBySlugInCommunity(
            request.Slug, request.CommunityId, request.UserId, cancellationToken);

        if (document == null)
            return Result.Failure<DocumentDetailDTO>(new NotFoundError("Document.NotFound", "Document not founded"));

        return document;
    }
}
