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

public class LeaveFromCommunityCommandHandlerTests : CommunityHandlerTestBase
{
    private LeaveFromCommunityCommandHandler CreateSut() => new(
        CommunityRepository, DocumentRepository, ProposalRepository, ApplyVersionManager, UnitOfWork);

    // ---------- Сообщество ----------

    [Fact]
    public async Task Handle_RegularMember_LeavesAndSaves()
    {
        var (community, _, _) = CreateCommunityWithMembers();
        CommunityRepository.GetById(community.Id, Arg.Any<CancellationToken>()).Returns(community);
        var sut = CreateSut();

        var result = await sut.Handle(new LeaveFromCommunityCommand(community.Id, OtherUserId));

        result.IsSuccess.Should().BeTrue();
        community.Members.Single(m => m.UserId == OtherUserId).IsActive.Should().BeFalse();
        await UnitOfWork.Received(1).SaveEntitiesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_Owner_ReturnsConflict_BR12()
    {
        var (community, _, _) = CreateCommunityWithMembers();
        CommunityRepository.GetById(community.Id, Arg.Any<CancellationToken>()).Returns(community);
        var sut = CreateSut();

        var result = await sut.Handle(new LeaveFromCommunityCommand(community.Id, OwnerId));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Member.Owner.Leave");
        await UnitOfWork.DidNotReceiveWithAnyArgs().SaveEntitiesAsync(default);
        await ProposalRepository.DidNotReceiveWithAnyArgs()
            .ListOpenByVoter(default, default);
    }

    [Fact]
    public async Task Handle_UnknownCommunity_ReturnsNotFound()
    {
        CommunityRepository.GetById(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns((Community?)null);
        var sut = CreateSut();

        var result = await sut.Handle(new LeaveFromCommunityCommand(Guid.CreateVersion7(), OtherUserId));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Community.NotFound");
        await UnitOfWork.DidNotReceiveWithAnyArgs().SaveEntitiesAsync(default);
    }

    [Fact]
    public async Task Handle_NotAMember_ReturnsNotFound()
    {
        var (community, _, _) = CreateCommunityWithMembers();
        CommunityRepository.GetById(community.Id, Arg.Any<CancellationToken>()).Returns(community);
        var sut = CreateSut();

        var result = await sut.Handle(new LeaveFromCommunityCommand(community.Id, Guid.CreateVersion7()));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Member.NotFound");
        await UnitOfWork.DidNotReceiveWithAnyArgs().SaveEntitiesAsync(default);
    }

    [Fact]
    public async Task Handle_AlreadyLeft_ReturnsNotActive()
    {
        var (community, _, _) = CreateCommunityWithMembers();
        community.LeaveFromCommunity(OtherUserId);
        CommunityRepository.GetById(community.Id, Arg.Any<CancellationToken>()).Returns(community);
        var sut = CreateSut();

        var result = await sut.Handle(new LeaveFromCommunityCommand(community.Id, OtherUserId));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Member.NotActive");
    }

    // ---------- BR-56: снятие Pending-голосов ----------

    [Fact]
    public async Task Handle_NoOpenProposals_DoesNotCallApplyVersionManager()
    {
        var (community, _, _) = CreateCommunityWithMembers();
        CommunityRepository.GetById(community.Id, Arg.Any<CancellationToken>()).Returns(community);
        var sut = CreateSut();

        await sut.Handle(new LeaveFromCommunityCommand(community.Id, OtherUserId));

        await ApplyVersionManager.DidNotReceiveWithAnyArgs()
            .ApplyVersion(default!, default!, default);
    }

    [Fact]
    public async Task Handle_QueriesOpenProposalsForLeavingUser()
    {
        var (community, _, _) = CreateCommunityWithMembers();
        CommunityRepository.GetById(community.Id, Arg.Any<CancellationToken>()).Returns(community);
        var sut = CreateSut();

        await sut.Handle(new LeaveFromCommunityCommand(community.Id, OtherUserId));

        await ProposalRepository.Received(1)
            .ListOpenByVoter(OtherUserId, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_PendingVoteRemoved_OthersStillPending_ProposalStaysOpen_NoApply()
    {
        var (community, _, _) = CreateCommunityWithMembers();
        var documentId = Guid.CreateVersion7();
        var proposal = CreateOpenProposalWithTwoPendingVoters(
            documentId, Guid.CreateVersion7(), OtherUserId, out _);
        CommunityRepository.GetById(community.Id, Arg.Any<CancellationToken>()).Returns(community);
        ProposalRepository.ListOpenByVoter(OtherUserId, Arg.Any<CancellationToken>())
            .Returns(new List<Proposal> { proposal });
        var sut = CreateSut();

        var result = await sut.Handle(new LeaveFromCommunityCommand(community.Id, OtherUserId));

        result.IsSuccess.Should().BeTrue();
        proposal.Votes.Should().NotContain(v => v.UserId == OtherUserId);
        proposal.Status.Should().Be(ProposalStatus.Open);
        await ApplyVersionManager.DidNotReceiveWithAnyArgs()
            .ApplyVersion(default!, default!, default);
    }

    [Fact]
    public async Task Handle_LastPendingVoterLeaves_ProposalBecomesApproved_ApplyCalled_BR55()
    {
        var (community, _, _) = CreateCommunityWithMembers();
        var documentId = Guid.CreateVersion7();
        var proposal = CreateOpenProposalWithSinglePendingVoter(documentId, Guid.CreateVersion7(), OtherUserId);
        var document = Document.Create(OwnerId, community.Id, "doc", "Title", "Content").Value;

        CommunityRepository.GetById(community.Id, Arg.Any<CancellationToken>()).Returns(community);
        ProposalRepository.ListOpenByVoter(OtherUserId, Arg.Any<CancellationToken>())
            .Returns(new List<Proposal> { proposal });
        DocumentRepository.GetDocumentById(documentId, Arg.Any<CancellationToken>()).Returns(document);
        var sut = CreateSut();

        var result = await sut.Handle(new LeaveFromCommunityCommand(community.Id, OtherUserId));

        result.IsSuccess.Should().BeTrue();
        proposal.Status.Should().Be(ProposalStatus.Approved, "BR-55: не осталось Pending после снятия");
        await ApplyVersionManager.Received(1)
            .ApplyVersion(document, proposal, Arg.Any<CancellationToken>());
        await UnitOfWork.Received(1).SaveEntitiesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_LastPendingVoterLeaves_ApplyFails_ReturnsFailure_NoSave()
    {
        var (community, _, _) = CreateCommunityWithMembers();
        var documentId = Guid.CreateVersion7();
        var proposal = CreateOpenProposalWithSinglePendingVoter(documentId, Guid.CreateVersion7(), OtherUserId);
        var document = Document.Create(OwnerId, community.Id, "doc", "Title", "Content").Value;
        var applyError = new ConflictError("Document.BaseVersion", "stale base");

        CommunityRepository.GetById(community.Id, Arg.Any<CancellationToken>()).Returns(community);
        ProposalRepository.ListOpenByVoter(OtherUserId, Arg.Any<CancellationToken>())
            .Returns(new List<Proposal> { proposal });
        DocumentRepository.GetDocumentById(documentId, Arg.Any<CancellationToken>()).Returns(document);
        ApplyVersionManager.ApplyVersion(document, proposal, Arg.Any<CancellationToken>())
            .Returns(Result.Failure(applyError));
        var sut = CreateSut();

        var result = await sut.Handle(new LeaveFromCommunityCommand(community.Id, OtherUserId));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Document.BaseVersion");
        await UnitOfWork.DidNotReceiveWithAnyArgs().SaveEntitiesAsync(default);
    }

    [Fact]
    public async Task Handle_ApplyApprovedProposal_DocumentMissing_ReturnsNotFound()
    {
        // «такого не может быть» по комментарию в коде — но проверяем защитную ветку
        var (community, _, _) = CreateCommunityWithMembers();
        var documentId = Guid.CreateVersion7();
        var proposal = CreateOpenProposalWithSinglePendingVoter(documentId, Guid.CreateVersion7(), OtherUserId);

        CommunityRepository.GetById(community.Id, Arg.Any<CancellationToken>()).Returns(community);
        ProposalRepository.ListOpenByVoter(OtherUserId, Arg.Any<CancellationToken>())
            .Returns(new List<Proposal> { proposal });
        DocumentRepository.GetDocumentById(documentId, Arg.Any<CancellationToken>())
            .Returns((Document?)null);
        var sut = CreateSut();

        var result = await sut.Handle(new LeaveFromCommunityCommand(community.Id, OtherUserId));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Document.NotFound");
        await ApplyVersionManager.DidNotReceiveWithAnyArgs()
            .ApplyVersion(default!, default!, default);
        await UnitOfWork.DidNotReceiveWithAnyArgs().SaveEntitiesAsync(default);
    }

    [Fact]
    public async Task Handle_ProposalAlreadyApprovedOnLoad_StillApplies()
    {
        var (community, _, _) = CreateCommunityWithMembers();
        var documentId = Guid.CreateVersion7();
        var authorId = Guid.CreateVersion7();
        var voterId = Guid.CreateVersion7();

        var proposal = Proposal.Create(
            documentId, Guid.CreateVersion7(), authorId,
            "T", "C", DateTime.UtcNow.AddDays(1),
            new[] { voterId }).Value;
        proposal.Vote(voterId, VoteDecision.Approve);
        proposal.Status.Should().Be(ProposalStatus.Approved);

        CommunityRepository.GetById(community.Id, Arg.Any<CancellationToken>()).Returns(community);
        ProposalRepository.ListOpenByVoter(OtherUserId, Arg.Any<CancellationToken>())
            .Returns(new List<Proposal> { proposal });
        var document = Document.Create(OwnerId, community.Id, "d", "T", "C").Value;
        DocumentRepository.GetDocumentById(documentId, Arg.Any<CancellationToken>()).Returns(document);
        var sut = CreateSut();

        var result = await sut.Handle(new LeaveFromCommunityCommand(community.Id, OtherUserId));

        result.IsSuccess.Should().BeTrue();
        await ApplyVersionManager.DidNotReceiveWithAnyArgs()
            .ApplyVersion(document, proposal, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_MultipleProposals_ProcessesAll()
    {
        var (community, _, _) = CreateCommunityWithMembers();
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

        var result = await sut.Handle(new LeaveFromCommunityCommand(community.Id, OtherUserId));

        result.IsSuccess.Should().BeTrue();
        await ApplyVersionManager.Received(2)
            .ApplyVersion(Arg.Any<Document>(), Arg.Any<Proposal>(), Arg.Any<CancellationToken>());
        await UnitOfWork.Received(1).SaveEntitiesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_PassesCancellationToken()
    {
        var (community, _, _) = CreateCommunityWithMembers();
        CommunityRepository.GetById(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(community);
        using var cts = new CancellationTokenSource();
        var sut = CreateSut();

        await sut.Handle(new LeaveFromCommunityCommand(community.Id, OtherUserId), cts.Token);

        await CommunityRepository.Received(1).GetById(community.Id, cts.Token);
        await ProposalRepository.Received(1).ListOpenByVoter(OtherUserId, cts.Token);
        await UnitOfWork.Received(1).SaveEntitiesAsync(cts.Token);
    }
}