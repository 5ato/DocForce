using DocForce.Domain.Proposals;
using DocForce.UnitTests.Domain.Fixtures;
using FluentAssertions;

namespace DocForce.UnitTests.Domain.Tests.Proposals;

public class ProposalRemoveVoterTests
{
    [Fact]
    public void RemoveVoter_Pending_RemovesVote_BR55()
    {
        var proposal = ProposalTestData.CreateValid(
            voterIds: new[] { ProposalTestData.Voter1, ProposalTestData.Voter2, ProposalTestData.Voter3 });

        var result = proposal.RemoveVoter(ProposalTestData.Voter1);

        result.IsSuccess.Should().BeTrue();
        proposal.Votes.Should().HaveCount(2);
        proposal.Votes.Should().NotContain(v => v.UserId == ProposalTestData.Voter1);
        proposal.Status.Should().Be(ProposalStatus.Open);
    }

    [Fact]
    public void RemoveVoter_WhoAlreadyVoted_Fails_BR55()
    {
        var proposal = ProposalTestData.CreateValid();
        proposal.Vote(ProposalTestData.Voter1, VoteDecision.Approve);

        var result = proposal.RemoveVoter(ProposalTestData.Voter1);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Proposal.Already");
        proposal.Votes.Should().ContainSingle(v => v.UserId == ProposalTestData.Voter1);
    }

    [Fact]
    public void RemoveVoter_NotInSnapshot_Fails_BR55()
    {
        var proposal = ProposalTestData.CreateValid();

        var result = proposal.RemoveVoter(Guid.CreateVersion7());

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Proposal.Voter");
    }

    [Fact]
    public void RemoveVoter_OnClosedProposal_Fails()
    {
        var proposal = ProposalTestData.CreateValid();
        proposal.Vote(ProposalTestData.Voter1, VoteDecision.Reject, "no");

        var result = proposal.RemoveVoter(ProposalTestData.Voter2);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Proposal.NotOpen");
    }

    [Fact]
    public void RemoveVoter_LeavingOnlyApproves_Approves_BR55()
    {
        var proposal = ProposalTestData.CreateValid(
            voterIds: new[] { ProposalTestData.Voter1, ProposalTestData.Voter2, ProposalTestData.Voter3 });
        proposal.Vote(ProposalTestData.Voter1, VoteDecision.Approve);
        proposal.Vote(ProposalTestData.Voter2, VoteDecision.Approve);

        var result = proposal.RemoveVoter(ProposalTestData.Voter3);

        result.IsSuccess.Should().BeTrue();
        proposal.Status.Should().Be(ProposalStatus.Approved, "BR-55: после снятия остались только Approve");
    }

    [Fact]
    public void RemoveVoter_LastVoter_ClosesExpired_BR55()
    {
        var proposal = ProposalTestData.CreateValid(voterIds: new[] { ProposalTestData.Voter1 });

        var result = proposal.RemoveVoter(ProposalTestData.Voter1);

        result.IsSuccess.Should().BeTrue();
        proposal.Votes.Should().BeEmpty();
        proposal.Status.Should().Be(ProposalStatus.Expired, "BR-55: голосующих не осталось → Expired");
    }

    [Fact]
    public void RemoveVoter_KeepsAlreadyCastVotes_BR55()
    {
        var proposal = ProposalTestData.CreateValid(
            voterIds: new[] { ProposalTestData.Voter1, ProposalTestData.Voter2, ProposalTestData.Voter3 });
        proposal.Vote(ProposalTestData.Voter1, VoteDecision.Approve);

        proposal.RemoveVoter(ProposalTestData.Voter2);

        proposal.VoteOf(ProposalTestData.Voter1).Decision.Should().Be(VoteDecision.Approve, "отданные голоса не отменяются");
        proposal.Votes.Should().HaveCount(2);
        proposal.Status.Should().Be(ProposalStatus.Open, "остался Pending у Voter3");
    }

    [Fact]
    public void RemoveVoter_WithReject_StaysRejected()
    {
        var proposal = ProposalTestData.CreateValid();
        proposal.Vote(ProposalTestData.Voter1, VoteDecision.Reject, "no");

        // после Reject предложение уже закрыто, RemoveVoter не применится
        proposal.RemoveVoter(ProposalTestData.Voter2).IsFailure.Should().BeTrue();
        proposal.Status.Should().Be(ProposalStatus.Rejected);
    }
}
