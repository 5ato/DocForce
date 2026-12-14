using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.DTOs.Document;
using DocForce.Application.Interfaces.Services;
using DocForce.Domain.Common;
using DocForce.Domain.Common.Errors;

namespace DocForce.Application.Features.Documents.Queries;

public record GetDocumentBySlugQuery(
    Guid CommunityId,
    Guid UserId,
    string Slug) : IRequest<Result<DocumentDetailUserView>>;

public class GetDocumentBySlugQueryHandler : IRequestHandler<GetDocumentBySlugQuery, Result<DocumentDetailUserView>>
{
    private readonly IReadDocumentService _readDocumentService;
    private readonly IReadPermissionService _readPermissionService;

    public GetDocumentBySlugQueryHandler(IReadDocumentService readDocumentService, IReadPermissionService readPermissionService)
    {
        _readDocumentService = readDocumentService;
        _readPermissionService = readPermissionService;
    }

    public async ValueTask<Result<DocumentDetailUserView>> Handle(GetDocumentBySlugQuery request, CancellationToken cancellationToken = default)
    {
        var document = await _readDocumentService.GetDocumentBySlugInCommunity(request.Slug, request.CommunityId, cancellationToken);

        if (document == null)
            return Result.Failure<DocumentDetailUserView>(new NotFoundError("Document.NotFound", "Document not founded"));

        var permissions = await _readPermissionService.GetAllPermissionFromUserId(request.CommunityId, request.UserId, cancellationToken);

        return new DocumentDetailUserView(
            document,
            permissions);
    }
}
