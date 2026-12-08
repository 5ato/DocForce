using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.DTOs.Common;
using DocForce.Application.DTOs.Document;
using DocForce.Application.Interfaces.Services;
using DocForce.Share;

namespace DocForce.Application.Features.Documents.Queries;

public record GetDocumentsQuery(
    Guid CommunityId,
    int Page = 1,
    int PageSize = 20) : IRequest<PagedResult<DocumentListItemDTO>>;

public class GetDocumentsQueryHandler : IRequestHandler<GetDocumentsQuery, PagedResult<DocumentListItemDTO>>
{
    private readonly IReadDocumentService _readDocumentService;

    public GetDocumentsQueryHandler(IReadDocumentService readDocumentService)
    {
        _readDocumentService = readDocumentService;
    }

    public async ValueTask<PagedResult<DocumentListItemDTO>> Handle(GetDocumentsQuery request, CancellationToken cancellationToken = default)
    {
        int page = request.Page < 1 ? 1 : request.Page;
        int pageSize = request.PageSize switch
        {
            < 1 => 20,
            > Constants.MaxPageSize => Constants.MaxPageSize,
            _ => request.PageSize
        };

        return await _readDocumentService.GetDocuments(request.CommunityId, page, pageSize, cancellationToken);
    }
}
