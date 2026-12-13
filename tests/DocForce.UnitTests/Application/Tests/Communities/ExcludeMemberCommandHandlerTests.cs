using DocForce.Application.Features.Community.Commands;
using DocForce.Domain.Common;
using DocForce.Domain.Common.Errors;
using DocForce.Domain.Communities;
using DocForce.Domain.Documents;
using DocForce.Domain.Proposals;
using DocForce.UnitTests.Application.Base;
using FluentAssertions;
using NSubstitute;

namespace DocForce.UnitTests.Application.Tests.Communities;

public class ExcludeMemberCommandHandlerTests : CommunityHandlerTestBase
{
    private ExcludeMemberCommandHandler CreateSut() => new(
        CommunityRepository, ProposalRepository, ApplyVersionManager, DocumentRepository, UnitOfWork);

    // ---------- Сообщество ----------

    [Fact]
    public async Task Handle_RegularMember_ExcludesAndSaves()
    {
        var (community, contributingMemberId, _) = CreateCommunityWithMembers();
        CommunityRepository.GetById(community.Id, Arg.Any<CancellationToken>()).Returns(community);
        var sut = CreateSut();

        var result = await sut.Handle(new ExcludeMemberCommand(community.Id, contributingMemberId));

        result.IsSuccess.Should().BeTrue();
        community.Members.Single(m => m.Id == contributingMemberId).IsActive.Should().BeFalse();
        await UnitOfWork.Received(1).SaveEntitiesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_Owner_ReturnsConflict_BR12()
    {
        var (community, _, _) = CreateCommunityWithMembers();
        var ownerMemberId = MemberIdOf(community, OwnerId);
        CommunityRepository.GetById(community.Id, Arg.Any<CancellationToken>()).Returns(community);
        var sut = CreateSut();

        var result = await sut.Handle(new ExcludeMemberCommand(community.Id, ownerMemberId));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Member.Owner.Exclude");
        await UnitOfWork.DidNotReceiveWithAnyArgs().SaveEntitiesAsync(default);
        await ProposalRepository.DidNotReceiveWithAnyArgs().ListOpenByVoter(default, default);
    }

    [Fact]
    public async Task Handle_UnknownCommunity_ReturnsNotFound()
    {
        CommunityRepository.GetById(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns((Community?)null);
        var sut = CreateSut();

        var result = await sut.Handle(new ExcludeMemberCommand(Guid.CreateVersion7(), Guid.CreateVersion7()));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Community.NotFound");
        await UnitOfWork.DidNotReceiveWithAnyArgs().SaveEntitiesAsync(default);
    }

    [Fact]
    public async Task Handle_UnknownMember_ReturnsNotFound()
    {
        var (community, _, _) = CreateCommunityWithMembers();
        CommunityRepository.GetById(community.Id, Arg.Any<CancellationToken>()).Returns(community);
        var sut = CreateSut();

        var result = await sut.Handle(new ExcludeMemberCommand(community.Id, Guid.CreateVersion7()));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Member.NotFound");
        await UnitOfWork.DidNotReceiveWithAnyArgs().SaveEntitiesAsync(default);
    }

    [Fact]
    public async Task Handle_AlreadyExcluded_ReturnsNotActive()
    {
        var (community, contributingMemberId, _) = CreateCommunityWithMembers();
        community.ExcludeMember(contributingMemberId);
        CommunityRepository.GetById(community.Id, Arg.Any<CancellationToken>()).Returns(community);
        var sut = CreateSut();

        var result = await sut.Handle(new ExcludeMemberCommand(community.Id, contributingMemberId));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Member.NotActive");
        await UnitOfWork.DidNotReceiveWithAnyArgs().SaveEntitiesAsync(default);
    }

    // ---------- BR-56: снятие Pending-голосов ----------

    [Fact]
    public async Task Handle_QueriesOpenProposalsForExcludedUser()
    {
        var (community, contributingMemberId, _) = CreateCommunityWithMembers();
        CommunityRepository.GetById(community.Id, Arg.Any<CancellationToken>()).Returns(community);
        var sut = CreateSut();

        await sut.Handle(new ExcludeMemberCommand(community.Id, contributingMemberId));

        await ProposalRepository.Received(1)
            .ListOpenByVoter(OtherUserId, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_NoOpenProposals_DoesNotCallApplyVersionManager()
    {
        var (community, contributingMemberId, _) = CreateCommunityWithMembers();
        CommunityRepository.GetById(community.Id, Arg.Any<CancellationToken>()).Returns(community);
        var sut = CreateSut();

        await sut.Handle(new ExcludeMemberCommand(community.Id, contributingMemberId));

        await ApplyVersionManager.DidNotReceiveWithAnyArgs()
            .ApplyVersion(default!, default!, default);
    }

    [Fact]
    public async Task Handle_PendingVoteRemoved_OthersStillPending_ProposalStaysOpen_NoApply()
    {
        var (community, contributingMemberId, _) = CreateCommunityWithMembers();
        var documentId = Guid.CreateVersion7();
        var proposal = CreateOpenProposalWithTwoPendingVoters(
            documentId, Guid.CreateVersion7(), OtherUserId, out _);
        CommunityRepository.GetById(community.Id, Arg.Any<CancellationToken>()).Returns(community);
        ProposalRepository.ListOpenByVoter(OtherUserId, Arg.Any<CancellationToken>())
            .Returns(new List<Proposal> { proposal });
        var sut = CreateSut();

        var result = await sut.Handle(new ExcludeMemberCommand(community.Id, contributingMemberId));

        result.IsSuccess.Should().BeTrue();
        proposal.Votes.Should().NotContain(v => v.UserId == OtherUserId);
        proposal.Status.Should().Be(ProposalStatus.Open);
        await ApplyVersionManager.DidNotReceiveWithAnyArgs()
            .ApplyVersion(default!, default!, default);
    }

    [Fact]
    public async Task Handle_LastPendingVoterExcluded_ProposalBecomesApproved_ApplyCalled_BR55()
    {
        var (community, contributingMemberId, _) = CreateCommunityWithMembers();
        var documentId = Guid.CreateVersion7();
        var proposal = CreateOpenProposalWithSinglePendingVoter(documentId, Guid.CreateVersion7(), OtherUserId);
        var document = Document.Create(OwnerId, community.Id, "doc", "Title", "Content").Value;

        CommunityRepository.GetById(community.Id, Arg.Any<CancellationToken>()).Returns(community);
        ProposalRepository.ListOpenByVoter(OtherUserId, Arg.Any<CancellationToken>())
            .Returns(new List<Proposal> { proposal });
        DocumentRepository.GetDocumentById(documentId, Arg.Any<CancellationToken>()).Returns(document);
        var sut = CreateSut();

        var result = await sut.Handle(new ExcludeMemberCommand(community.Id, contributingMemberId));

        result.IsSuccess.Should().BeTrue();
        proposal.Status.Should().Be(ProposalStatus.Approved, "BR-55: не осталось Pending после снятия");
        await ApplyVersionManager.Received(1)
            .ApplyVersion(document, proposal, Arg.Any<CancellationToken>());
        await UnitOfWork.Received(1).SaveEntitiesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_LastPendingVoterExcluded_ApplyFails_ReturnsFailure_NoSave()
    {
        var (community, contributingMemberId, _) = CreateCommunityWithMembers();
        var documentId = Guid.CreateVersion7();
        var proposal = CreateOpenProposalWithSinglePendingVoter(documentId, Guid.CreateVersion7(), OtherUserId);
        var document = Document.Create(OwnerId, community.Id, "doc", "Title", "Content").Value;
        ApplyVersionManager.ApplyVersion(document, proposal, Arg.Any<CancellationToken>())
            .Returns(Result.Failure(new ConflictError("Document.BaseVersion", "stale")));

        CommunityRepository.GetById(community.Id, Arg.Any<CancellationToken>()).Returns(community);
        ProposalRepository.ListOpenByVoter(OtherUserId, Arg.Any<CancellationToken>())
            .Returns(new List<Proposal> { proposal });
        DocumentRepository.GetDocumentById(documentId, Arg.Any<CancellationToken>()).Returns(document);
        var sut = CreateSut();

        var result = await sut.Handle(new ExcludeMemberCommand(community.Id, contributingMemberId));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Document.BaseVersion");
        await UnitOfWork.DidNotReceiveWithAnyArgs().SaveEntitiesAsync(default);
    }

    [Fact]
    public async Task Handle_ApplyApprovedProposal_DocumentMissing_ReturnsNotFound()
    {
        var (community, contributingMemberId, _) = CreateCommunityWithMembers();
        var documentId = Guid.CreateVersion7();
        var proposal = CreateOpenProposalWithSinglePendingVoter(documentId, Guid.CreateVersion7(), OtherUserId);

        CommunityRepository.GetById(community.Id, Arg.Any<CancellationToken>()).Returns(community);
        ProposalRepository.ListOpenByVoter(OtherUserId, Arg.Any<CancellationToken>())
            .Returns(new List<Proposal> { proposal });
        DocumentRepository.GetDocumentById(documentId, Arg.Any<CancellationToken>())
            .Returns((Document?)null);
        var sut = CreateSut();

        var result = await sut.Handle(new ExcludeMemberCommand(community.Id, contributingMemberId));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Document.NotFound");
        await ApplyVersionManager.DidNotReceiveWithAnyArgs()
            .ApplyVersion(default!, default!, default);
        await UnitOfWork.DidNotReceiveWithAnyArgs().SaveEntitiesAsync(default);
    }

    [Fact]
    public async Task Handle_MultipleProposals_ProcessesAll()
    {
        var (community, contributingMemberId, _) = CreateCommunityWithMembers();
        var d1 = Guid.CreateVersion7();
        var d2 = Guid.CreateVersion7();
        var p1 = CreateOpenProposalWithSinglePendingVoter(d1, Guid.CreateVersion7(), OtherUserId);
        var p2 = CreateOpenProposalWithSinglePendingVoter(d2, Guid.CreateVersion7(), OtherUserId);
        var doc1 = Document.Create(OwnerId, community.Id, "d1", "T", "C").Value;
        var doc2 = Document.Create(OwnerId, community.Id, "d2", "T", "C").Value;

        CommunityRepository.GetById(community.Id, Arg.Any<CancellationToken>()).Returns(community);
        ProposalRepository.ListOpenByVoter(OtherUserId, Arg.Any<CancellationToken>())
            .Returns(new List<Proposal> { p1, p2 });
        DocumentRepository.GetDocumentById(d1, Arg.Any<CancellationToken>()).Returns(doc1);
        DocumentRepository.GetDocumentById(d2, Arg.Any<CancellationToken>()).Returns(doc2);
        var sut = CreateSut();

        var result = await sut.Handle(new ExcludeMemberCommand(community.Id, contributingMemberId));

        result.IsSuccess.Should().BeTrue();
        await ApplyVersionManager.Received(2)
            .ApplyVersion(Arg.Any<Document>(), Arg.Any<Proposal>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ResolvesExcludedUserId_BeforeQueringProposals()
    {
        // Регрессия: после ExcludeMember участник становится неактивным, но остаётся в коллекции.
        // Хендлер достаёт UserId через Members.FirstOrDefault(m => m.Id == memberId).UserId — это должно работать.
        var (community, readerMemberId, _) = CreateCommunityWithMembers();
        var readerUserId = community.Members.Single(m => m.Id == readerMemberId).UserId;
        CommunityRepository.GetById(community.Id, Arg.Any<CancellationToken>()).Returns(community);
        var sut = CreateSut();

        await sut.Handle(new ExcludeMemberCommand(community.Id, readerMemberId));

        await ProposalRepository.Received(1)
            .ListOpenByVoter(readerUserId, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_PassesCancellationToken()
    {
        var (community, contributingMemberId, _) = CreateCommunityWithMembers();
        CommunityRepository.GetById(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(community);
        using var cts = new CancellationTokenSource();
        var sut = CreateSut();

        await sut.Handle(new ExcludeMemberCommand(community.Id, contributingMemberId), cts.Token);

        await CommunityRepository.Received(1).GetById(community.Id, cts.Token);
        await ProposalRepository.Received(1).ListOpenByVoter(OtherUserId, cts.Token);
        await UnitOfWork.Received(1).SaveEntitiesAsync(cts.Token);
    }
}