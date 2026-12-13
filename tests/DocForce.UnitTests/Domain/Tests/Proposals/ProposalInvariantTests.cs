using DocForce.Domain.Proposals;
using DocForce.UnitTests.Domain.Fixtures;
using FluentAssertions;

namespace DocForce.UnitTests.Domain.Tests.Proposals;

public class ProposalInvariantTests
{
    [Fact]
    public void Invariant_NoTwoVotesForSameProposalAndUser()
    {
        var proposal = ProposalTestData.CreateValid(
            voterIds: new[] { ProposalTestData.Voter1, ProposalTestData.Voter1, ProposalTestData.Voter2 });

        proposal.Votes.Select(v => v.UserId).Should().OnlyHaveUniqueItems();
        proposal.Votes.Should().HaveCount(2);
    }

    [Fact]
    public void Invariant_OpenProposalVoteCount_EqualsSnapshotMinusRemoved()
    {
        var proposal = ProposalTestData.CreateValid(
            voterIds: new[] { ProposalTestData.Voter1, ProposalTestData.Voter2, ProposalTestData.Voter3 });

        proposal.RemoveVoter(ProposalTestData.Voter1);

        proposal.Votes.Should().HaveCount(2, "3 в снимке − 1 снятый");
        proposal.Status.Should().Be(ProposalStatus.Open);
    }

    [Fact]
    public void Invariant_ClosedProposalNeverChanges()
    {
        var proposal = ProposalTestData.CreateValid();
        proposal.Vote(ProposalTestData.Voter1, VoteDecision.Reject, "no");

        var statusBefore = proposal.Status;

        proposal.Vote(ProposalTestData.Voter2, VoteDecision.Approve).IsFailure.Should().BeTrue();
        proposal.Withdraw(ProposalTestData.AuthorId).IsFailure.Should().BeTrue();
        proposal.RemoveVoter(ProposalTestData.Voter3).IsFailure.Should().BeTrue();
        proposal.Expire();
        proposal.MarkOutdated();

        proposal.Status.Should().Be(statusBefore);
    }

    [Fact]
    public void Invariant_AllVotesBelongToThisProposal()
    {
        var proposal = ProposalTestData.CreateValid();

        proposal.Votes.Should().OnlyContain(v => v.ProposalId == proposal.Id);
    }

    [Fact]
    public void Invariant_StatusIsOpenWithoutUnanimity()
    {
        // есть Pending → не Approved, нет Reject → не Rejected
        var proposal = ProposalTestData.CreateValid();
        proposal.Vote(ProposalTestData.Voter1, VoteDecision.Approve);

        proposal.Status.Should().Be(ProposalStatus.Open);
    }
}
