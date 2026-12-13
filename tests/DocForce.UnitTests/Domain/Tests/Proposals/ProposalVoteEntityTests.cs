using DocForce.Domain.Proposals;
using FluentAssertions;

namespace DocForce.UnitTests.Domain.Tests.Proposals;

public class ProposalVoteEntityTests
{
    private static readonly Guid ProposalId = Guid.CreateVersion7();
    private static readonly Guid UserId = Guid.CreateVersion7();

    [Fact]
    public void Create_IsPendingByDefault()
    {
        var vote = ProposalVote.Create(ProposalId, UserId);

        vote.ProposalId.Should().Be(ProposalId);
        vote.UserId.Should().Be(UserId);
        vote.Decision.Should().Be(VoteDecision.Pending);
        vote.IsPending.Should().BeTrue();
        vote.DecidedAt.Should().BeNull();
        vote.Comment.Should().BeNullOrEmpty();
    }

    [Theory]
    [InlineData(VoteDecision.Approve)]
    [InlineData(VoteDecision.Reject)]
    public void Decide_Valid_SetsDecisionAndTimestamp(VoteDecision decision)
    {
        var vote = ProposalVote.Create(ProposalId, UserId);

        var result = vote.Decide(decision, "comment");

        result.IsSuccess.Should().BeTrue();
        vote.Decision.Should().Be(decision);
        vote.Comment.Should().Be("comment");
        vote.DecidedAt.Should().NotBeNull();
        vote.IsPending.Should().BeFalse();
    }

    [Fact]
    public void Decide_Twice_Fails()
    {
        var vote = ProposalVote.Create(ProposalId, UserId);
        vote.Decide(VoteDecision.Approve);

        var result = vote.Decide(VoteDecision.Reject, "no");

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Proposal.Already");
    }

    [Fact]
    public void Decide_Pending_Fails()
    {
        var vote = ProposalVote.Create(ProposalId, UserId);

        var result = vote.Decide(VoteDecision.Pending);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Proposal.Decision");
    }

    [Fact]
    public void Decide_TrimsComment()
    {
        var vote = ProposalVote.Create(ProposalId, UserId);

        vote.Decide(VoteDecision.Approve, "  ok  ");

        vote.Comment.Should().Be("ok");
    }
}
