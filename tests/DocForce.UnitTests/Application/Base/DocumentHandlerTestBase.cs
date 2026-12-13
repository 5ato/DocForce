using DocForce.Application.Interfaces;
using DocForce.Domain.Communities;
using DocForce.Domain.Documents;
using DocForce.Domain.Proposals;
using DocForce.Domain.Users;
using NSubstitute;

namespace DocForce.UnitTests.Application.Base;

public abstract class DocumentHandlerTestBase
{
    protected readonly IDocumentRepository DocumentRepository = Substitute.For<IDocumentRepository>();
    protected readonly ICommunityRepository CommunityRepository = Substitute.For<ICommunityRepository>();
    protected readonly IUserRepository UserRepository = Substitute.For<IUserRepository>();
    protected readonly IProposalRepository ProposalRepository = Substitute.For<IProposalRepository>();
    protected readonly IUnitOfWork UnitOfWork = Substitute.For<IUnitOfWork>();

    protected static readonly Guid CommunityId = Guid.CreateVersion7();
    protected static readonly Guid AuthorId = Guid.CreateVersion7();
    protected const string ValidSlug = "deploy-guide";
    protected const string ValidTitle = "Deploy Guide";
    protected const string ValidContent = "# Deploy\nStep 1...";

    protected DocumentHandlerTestBase()
    {
        CommunityRepository.ExistById(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(true);
        UserRepository.UserExistById(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(true);
        DocumentRepository.SlugExistInCommunity(
                Arg.Any<string>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(false);
    }

    protected static Document CreateValidDocument(
        Guid? ownerId = null, Guid? communityId = null,
        string slug = ValidSlug, string title = ValidTitle, string content = ValidContent)
        => Document.Create(ownerId ?? AuthorId, communityId ?? CommunityId, slug, title, content).Value;

    protected static Proposal CreateValidProposal(
        Guid documentId, Guid? baseVersionId = null, Guid? authorId = null)
        => Proposal.Create(documentId, baseVersionId ?? Guid.CreateVersion7(), authorId ?? Guid.CreateVersion7(),
            "T", "C", DateTime.UtcNow.AddDays(7), [Guid.CreateVersion7()]).Value;
}
