using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.Interfaces;
using DocForce.Domain.Common;
using DocForce.Domain.Common.Errors;
using DocForce.Domain.Communities;
using DocForce.Domain.Documents;
using DocForce.Domain.Users;

namespace DocForce.Application.Features.Documents.Commands;

public record CreateDocumentCommand(
    Guid CommunityId,
    Guid AuthorId,
    string Slug,
    string Title,
    string Content) : IRequest<Result>;


public class CreateDocumentCommandHandler : IRequestHandler<CreateDocumentCommand, Result>
{
    private readonly IDocumentRepository _documentRepository;
    private readonly ICommunityRepository _communityRepository;
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CreateDocumentCommandHandler(
        IDocumentRepository documentRepository, 
        IUnitOfWork unitOfWork,
        ICommunityRepository communityRepository,
        IUserRepository userRepository)
    {
        _documentRepository = documentRepository;
        _unitOfWork = unitOfWork;
        _communityRepository = communityRepository;
        _userRepository = userRepository;
    }

    public async ValueTask<Result> Handle(CreateDocumentCommand request, CancellationToken cancellationToken = default)
    {
        var normalized = request.Slug.Trim().ToLowerInvariant();
        if (await _documentRepository.SlugExistInCommunity(normalized, request.CommunityId, cancellationToken))
            return Result.Failure(DocumentError.SlugTaken());

        if (!await _communityRepository.ExistsMemberAsync(request.AuthorId, request.CommunityId, cancellationToken))
            return Result.Failure(new UnauthorizedError("Document.Community", "You cannot create document in another community"));

        var community = await _communityRepository.ExistById(request.CommunityId, cancellationToken);
        if (!community)
            return Result.Failure(new NotFoundError("Community.NotFound", "Community not founded"));

        var user = await _userRepository.UserExistById(request.AuthorId, cancellationToken);
        if (!user)
            return Result.Failure(new NotFoundError("User.NotFound", "User not founded"));

        var newDocumentResult = Document.Create(
            request.AuthorId, request.CommunityId, request.Slug, request.Title, request.Content);
        if (newDocumentResult.IsFailure)
            return newDocumentResult;

        await _documentRepository.AddAsync(newDocumentResult.Value, cancellationToken);
        await _unitOfWork.SaveEntitiesAsync(cancellationToken);

        return Result.Success();
    }
}
