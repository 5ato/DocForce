using DocForce.Application.Interfaces;
using DocForce.Domain.Common;
using DocForce.Domain.Communities;
using DocForce.Domain.Documents;
using DocForce.Domain.DomainServices;
using DocForce.Domain.Proposals;
using DocForce.Domain.Users;
using NSubstitute;

namespace DocForce.UnitTests.Application.Base;

public abstract class CommunityHandlerTestBase
{
    protected readonly ICommunityRepository CommunityRepository = Substitute.For<ICommunityRepository>();
    protected readonly IUserRepository UserRepository = Substitute.For<IUserRepository>();
    protected readonly IDocumentRepository DocumentRepository = Substitute.For<IDocumentRepository>();
    protected readonly IProposalRepository ProposalRepository = Substitute.For<IProposalRepository>();
    protected readonly IApplyVersionManager ApplyVersionManager = Substitute.For<IApplyVersionManager>();
    protected readonly IUnitOfWork UnitOfWork = Substitute.For<IUnitOfWork>();

    protected static readonly Guid OwnerId = Guid.CreateVersion7();
    protected static readonly Guid OtherUserId = Guid.CreateVersion7();

    protected CommunityHandlerTestBase()
    {
        UserRepository.UserExistById(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(true);
        // по умолчанию у пользователя нет открытых предложений
        ProposalRepository.ListOpenByVoter(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(new List<Proposal>());
        ApplyVersionManager.ApplyVersion(
                Arg.Any<Document>(), Arg.Any<Proposal>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success());
    }

    /// <summary>Сообщество с владельцем (Maintainer), Contrib и Reader.</summary>
    protected static (Community community, Guid contributingMemberId, Guid readerMemberId)
        CreateCommunityWithMembers()
    {
        var community = Community.Create("Team", OwnerId).Value;
        var contributorRoleId = community.Roles.Single(r => r.Name == Role.Contributor).Id;
        var readerRoleId = community.Roles.Single(r => r.Name == Role.Reader).Id;

        community.AddMember(OtherUserId, contributorRoleId);
        var thirdUser = Guid.CreateVersion7();
        community.AddMember(thirdUser, readerRoleId);

        var contributingMemberId = community.Members.Single(m => m.UserId == OtherUserId).Id;
        var readerMemberId = community.Members.Single(m => m.UserId == thirdUser).Id;
        return (community, contributingMemberId, readerMemberId);
    }

    /// <summary>Открытое предложение документа, где <paramref name="userId"/> — единственный Pending-голосующий.</summary>
    protected static Proposal CreateOpenProposalWithSinglePendingVoter(
        Guid documentId,
        Guid baseVersionId,
        Guid userId,
        Guid? authorId = null)
    {
        var id = authorId ?? Guid.CreateVersion7();
        var proposal = Proposal.Create(
            documentId: documentId,
            baseVersionId: baseVersionId,
            authorId: id, // автор НЕ голосующий
            title: "Fix",
            content: "New content",
            expiresAt: DateTime.UtcNow.AddDays(1),
            voterIds: new[] { userId, id }).Value;

        return proposal;
    }

    /// <summary>Открытое предложение, где <paramref name="userId"/> — один из двух Pending-голосующих.</summary>
    protected static Proposal CreateOpenProposalWithTwoPendingVoters(
        Guid documentId,
        Guid baseVersionId,
        Guid userId,
        out Guid otherVoterId,
        Guid? authorId = null)
    {
        var id = authorId ?? Guid.CreateVersion7();
        otherVoterId = Guid.CreateVersion7();
        return Proposal.Create(
            documentId: documentId,
            baseVersionId: baseVersionId,
            authorId: id,
            title: "Fix",
            content: "New content",
            expiresAt: DateTime.UtcNow.AddDays(1),
            voterIds: new[] { userId, otherVoterId, id }).Value;
    }

    protected static Guid MemberIdOf(Community c, Guid userId)
        => c.Members.Single(m => m.UserId == userId).Id;

    protected static Guid RoleIdOf(Community c, string roleName)
        => c.Roles.Single(r => r.Name.Equals(roleName, StringComparison.OrdinalIgnoreCase)).Id;
}
