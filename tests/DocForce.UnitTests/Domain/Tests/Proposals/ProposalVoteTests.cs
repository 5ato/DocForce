using DocForce.Domain.Proposals;
using DocForce.UnitTests.Domain.Fixtures;
using FluentAssertions;

namespace DocForce.UnitTests.Domain.Tests.Proposals;

public class ProposalVoteTests
{
    [Fact]
    public void Vote_ApproveBySnapshotMember_IsRecorded_BR46()
    {
        var proposal = ProposalTestData.CreateValid();

        var result = proposal.Vote(ProposalTestData.Voter1, VoteDecision.Approve);

        result.IsSuccess.Should().BeTrue();
        proposal.VoteOf(ProposalTestData.Voter1).Decision.Should().Be(VoteDecision.Approve);
        proposal.VoteOf(ProposalTestData.Voter1).DecidedAt.Should().NotBeNull();
        proposal.Status.Should().Be(ProposalStatus.Open, "есть ещё Pending");
    }

    [Fact]
    public void Vote_NotInSnapshot_Fails_BR46()
    {
        var proposal = ProposalTestData.CreateValid();

        var result = proposal.Vote(Guid.CreateVersion7(), VoteDecision.Approve);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Proposal.Voter");
    }

    [Fact]
    public void Vote_Twice_Fails_BR48()
    {
        var proposal = ProposalTestData.CreateValid();
        proposal.Vote(ProposalTestData.Voter1, VoteDecision.Approve);

        var result = proposal.Vote(ProposalTestData.Voter1, VoteDecision.Approve);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Proposal.Already");
    }

    [Fact]
    public void Vote_ChangeDecisionAfterVote_Fails_BR48()
    {
        var proposal = ProposalTestData.CreateValid();
        proposal.Vote(ProposalTestData.Voter1, VoteDecision.Approve);

        var result = proposal.Vote(ProposalTestData.Voter1, VoteDecision.Reject, "changed mind");

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Proposal.Already");
        proposal.VoteOf(ProposalTestData.Voter1).Decision.Should().Be(VoteDecision.Approve);
    }

    [Fact]
    public void Vote_WithPendingDecision_Fails()
    {
        var proposal = ProposalTestData.CreateValid();

        var result = proposal.Vote(ProposalTestData.Voter1, VoteDecision.Pending);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Proposal.Decision");
    }

    [Fact]
    public void Vote_Reject_ClosesImmediately_BR49()
    {
        var proposal = ProposalTestData.CreateValid();

        var result = proposal.Vote(ProposalTestData.Voter1, VoteDecision.Reject, "wrong");

        result.IsSuccess.Should().BeTrue();
        proposal.Status.Should().Be(ProposalStatus.Rejected);
        proposal.ClosedAt.Should().NotBeNull();
    }

    [Fact]
    public void Vote_Reject_AfterSomeApproves_StillRejected_BR49()
    {
        var proposal = ProposalTestData.CreateValid();
        proposal.Vote(ProposalTestData.Voter1, VoteDecision.Approve);
        proposal.Vote(ProposalTestData.Voter2, VoteDecision.Approve);

        proposal.Vote(ProposalTestData.Voter3, VoteDecision.Reject, "no");

        proposal.Status.Should().Be(ProposalStatus.Rejected);
    }

    [Fact]
    public void Vote_AllApprove_Approved_BR50()
    {
        var proposal = ProposalTestData.CreateValid();

        proposal.Vote(ProposalTestData.Voter1, VoteDecision.Approve).IsSuccess.Should().BeTrue();
        proposal.Status.Should().Be(ProposalStatus.Open);
        proposal.Vote(ProposalTestData.Voter2, VoteDecision.Approve).IsSuccess.Should().BeTrue();
        proposal.Status.Should().Be(ProposalStatus.Open);
        proposal.Vote(ProposalTestData.Voter3, VoteDecision.Approve).IsSuccess.Should().BeTrue();

        proposal.Status.Should().Be(ProposalStatus.Approved);
        proposal.ClosedAt.Should().NotBeNull();
    }

    [Fact]
    public void Vote_OnClosedProposal_Fails_BR47()
    {
        var proposal = ProposalTestData.CreateValid();
        proposal.Vote(ProposalTestData.Voter1, VoteDecision.Reject, "no"); // закрывает

        var result = proposal.Vote(ProposalTestData.Voter2, VoteDecision.Approve);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Proposal.NotOpen");
    }

    [Fact]
    public void Vote_AfterExpiry_Fails_BR47()
    {
        var proposal = ProposalTestData.CreateExpired();

        var result = proposal.Vote(ProposalTestData.Voter1, VoteDecision.Approve);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Proposal.Expired");
        proposal.Status.Should().Be(ProposalStatus.Open, "сам Vote не переводит в Expired — это делает фон/Expire()");
    }

    [Fact]
    public void Vote_UpdatesTimestamp()
    {
        var proposal = ProposalTestData.CreateValid();
        var before = proposal.UpdatedAt;

        proposal.Vote(ProposalTestData.Voter1, VoteDecision.Approve);

        proposal.UpdatedAt.Should().BeOnOrAfter(before);
    }

    [Fact]
    public void Vote_WithComment_StoredTrimmed()
    {
        var proposal = ProposalTestData.CreateValid();

        proposal.Vote(ProposalTestData.Voter1, VoteDecision.Approve, "  lgtm  ");

        proposal.VoteOf(ProposalTestData.Voter1).Comment.Should().Be("lgtm");
    }
}
