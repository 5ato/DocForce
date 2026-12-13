using DocForce.Domain.Proposals;
using DocForce.UnitTests.Domain.Fixtures;
using FluentAssertions;

namespace DocForce.UnitTests.Domain.Tests.Proposals;

public class ProposalCloseTests
{
    [Fact]
    public void Withdraw_ByAuthor_ClosesWithdrawn_BR53()
    {
        var proposal = ProposalTestData.CreateValid(authorId: ProposalTestData.AuthorId);

        var result = proposal.Withdraw(ProposalTestData.AuthorId);

        result.IsSuccess.Should().BeTrue();
        proposal.Status.Should().Be(ProposalStatus.Withdrawn);
        proposal.ClosedAt.Should().NotBeNull();
    }

    [Fact]
    public void Withdraw_ByNonAuthor_Fails_BR53()
    {
        var proposal = ProposalTestData.CreateValid(authorId: ProposalTestData.AuthorId);

        var result = proposal.Withdraw(ProposalTestData.Voter1);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Proposal.NoAuthor");
        proposal.Status.Should().Be(ProposalStatus.Open);
    }

    [Fact]
    public void Withdraw_WhenNotOpen_Fails_BR53()
    {
        var proposal = ProposalTestData.CreateValid(authorId: ProposalTestData.AuthorId);
        proposal.Withdraw(ProposalTestData.AuthorId);

        var result = proposal.Withdraw(ProposalTestData.AuthorId);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Proposal.NotOpen");
    }

    [Fact]
    public void Expire_BeforeDeadline_DoesNothing()
    {
        var proposal = ProposalTestData.CreateValid();

        proposal.Expire();

        proposal.Status.Should().Be(ProposalStatus.Open);
    }

    [Fact]
    public void Expire_AfterDeadline_ClosesExpired_BR54()
    {
        var proposal = ProposalTestData.CreateExpired();

        proposal.Expire();

        proposal.Status.Should().Be(ProposalStatus.Expired);
        proposal.ClosedAt.Should().NotBeNull();
    }

    [Fact]
    public void Expire_OnClosed_DoesNothing()
    {
        var proposal = ProposalTestData.CreateValid();
        proposal.Vote(ProposalTestData.Voter1, VoteDecision.Reject, "no");
        var statusBefore = proposal.Status;

        proposal.Expire();

        proposal.Status.Should().Be(statusBefore);
    }

    [Fact]
    public void MarkOutdated_Open_ClosesOutdated_BR52()
    {
        var proposal = ProposalTestData.CreateValid();

        proposal.MarkOutdated();

        proposal.Status.Should().Be(ProposalStatus.Outdated);
        proposal.ClosedAt.Should().NotBeNull();
    }

    [Fact]
    public void MarkOutdated_AlreadyClosed_DoesNothing()
    {
        var proposal = ProposalTestData.CreateValid();
        proposal.Vote(ProposalTestData.Voter1, VoteDecision.Approve);
        proposal.Vote(ProposalTestData.Voter2, VoteDecision.Approve);
        proposal.Vote(ProposalTestData.Voter3, VoteDecision.Approve);
        proposal.Status.Should().Be(ProposalStatus.Approved);

        proposal.MarkOutdated();

        proposal.Status.Should().Be(ProposalStatus.Approved, "закрытое предложение не меняется");
    }
}
