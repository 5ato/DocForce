using DocForce.Domain.Proposals;
using DocForce.Share;
using DocForce.UnitTests.Domain.Fixtures;
using FluentAssertions;

namespace DocForce.UnitTests.Domain.Tests.Proposals;

public class ProposalCreateTests
{
    [Fact]
    public void Create_WithValidData_CreatesOpenProposal()
    {
        var proposal = ProposalTestData.CreateValid();

        proposal.Status.Should().Be(ProposalStatus.Open);
        proposal.IsOpen.Should().BeTrue();
        proposal.ClosedAt.Should().BeNull();
        proposal.DocumentId.Should().Be(ProposalTestData.DocumentId);
        proposal.BaseVersionId.Should().Be(ProposalTestData.BaseVersionId);
        proposal.AuthorId.Should().Be(ProposalTestData.AuthorId);
        proposal.Title.Should().Be(ProposalTestData.ValidTitle);
        proposal.Content.Should().Be(ProposalTestData.ValidContent);
        proposal.Description.Should().Be("fix typo");
    }

    [Fact]
    public void Create_SnapshotsVotersAsPending_BR44()
    {
        var voters = new[] { ProposalTestData.Voter1, ProposalTestData.Voter2, ProposalTestData.Voter3 };

        var proposal = ProposalTestData.CreateValid(voterIds: voters);

        proposal.Votes.Should().HaveCount(3);
        proposal.Votes.Select(v => v.UserId).Should().BeEquivalentTo(voters);
        proposal.Votes.Should().OnlyContain(v => v.Decision == VoteDecision.Pending);
        proposal.Votes.Should().OnlyContain(v => v.ProposalId == proposal.Id);
    }

    [Fact]
    public void Create_DeduplicatesVoterIds_BR44()
    {
        var proposal = ProposalTestData.CreateValid(
            voterIds: new[] { ProposalTestData.Voter1, ProposalTestData.Voter1, ProposalTestData.Voter2 });

        proposal.Votes.Should().HaveCount(2, "дубликаты в voterIds схлопываются");
    }

    [Fact]
    public void Create_WithoutVoters_Fails_BR44()
    {
        var result = Proposal.Create(
            ProposalTestData.DocumentId,
            ProposalTestData.BaseVersionId,
            ProposalTestData.AuthorId,
            ProposalTestData.ValidTitle,
            ProposalTestData.ValidContent,
            ProposalTestData.FutureExpiry,
            Array.Empty<Guid>());

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Proposal.Vote");
    }

    [Fact]
    public void Create_AuthorIsVoter_AuthorVoteIsApproveAndPendingOthers_BR45()
    {
        var proposal = ProposalTestData.CreateValid(
            authorId: ProposalTestData.AuthorId,
            voterIds: new[] { ProposalTestData.AuthorId, ProposalTestData.Voter1, ProposalTestData.Voter2 });

        proposal.VoteOf(ProposalTestData.AuthorId).Decision.Should().Be(VoteDecision.Approve);
        proposal.VoteOf(ProposalTestData.AuthorId).DecidedAt.Should().NotBeNull();
        proposal.VoteOf(ProposalTestData.Voter1).Decision.Should().Be(VoteDecision.Pending);
        proposal.Status.Should().Be(ProposalStatus.Open, "остались Pending — не единогласно");
    }

    [Fact]
    public void Create_AuthorIsOnlyVoter_ImmediatelyApproved_BR45()
    {
        var proposal = ProposalTestData.CreateValid(
            authorId: ProposalTestData.AuthorId,
            voterIds: new[] { ProposalTestData.AuthorId });

        proposal.Status.Should().Be(ProposalStatus.Approved);
        proposal.ClosedAt.Should().NotBeNull();
        proposal.IsOpen.Should().BeFalse();
    }

    [Fact]
    public void Create_AuthorNotInVoterSnapshot_NoAutoApprove_BR44()
    {
        // автор не голосующий — его голос не создаётся, снимок не меняется
        var proposal = ProposalTestData.CreateValid(
            authorId: ProposalTestData.AuthorId,
            voterIds: new[] { ProposalTestData.Voter1, ProposalTestData.Voter2 });

        proposal.Votes.Should().NotContain(v => v.UserId == ProposalTestData.AuthorId);
        proposal.Status.Should().Be(ProposalStatus.Open);
    }

    [Fact]
    public void Create_WithExpiresAtInPast_Fails_BR43()
    {
        var result = Proposal.Create(
            ProposalTestData.DocumentId,
            ProposalTestData.BaseVersionId,
            ProposalTestData.AuthorId,
            ProposalTestData.ValidTitle,
            ProposalTestData.ValidContent,
            DateTime.UtcNow.AddMinutes(-1),
            new[] { ProposalTestData.Voter1 });

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Proposal.ExpiresAt");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithEmptyTitle_Fails_BR42(string? title)
    {
        var result = Proposal.Create(
            ProposalTestData.DocumentId,
            ProposalTestData.BaseVersionId,
            ProposalTestData.AuthorId,
            title!,
            ProposalTestData.ValidContent,
            ProposalTestData.FutureExpiry,
            new[] { ProposalTestData.Voter1 });

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Proposal.Title");
    }

    [Fact]
    public void Create_WithTooShortTitle_Fails()
    {
        var title = new string('a', Constants.DocumentVersionTitleMinLength - 1);

        var result = Proposal.Create(
            ProposalTestData.DocumentId,
            ProposalTestData.BaseVersionId,
            ProposalTestData.AuthorId,
            title,
            ProposalTestData.ValidContent,
            ProposalTestData.FutureExpiry,
            new[] { ProposalTestData.Voter1 });

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Proposal.Title");
    }

    [Fact]
    public void Create_WithTooLongTitle_Fails()
    {
        var title = new string('a', Constants.DocumentVersionTitleMaxLength + 1);

        var result = Proposal.Create(
            ProposalTestData.DocumentId,
            ProposalTestData.BaseVersionId,
            ProposalTestData.AuthorId,
            title,
            ProposalTestData.ValidContent,
            ProposalTestData.FutureExpiry,
            new[] { ProposalTestData.Voter1 });

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Proposal.Title");
    }

    [Fact]
    public void Create_WithTooLongContent_Fails()
    {
        var content = new string('a', Constants.DocumentVersionContentMaxLength + 1);

        var result = Proposal.Create(
            ProposalTestData.DocumentId,
            ProposalTestData.BaseVersionId,
            ProposalTestData.AuthorId,
            ProposalTestData.ValidTitle,
            content,
            ProposalTestData.FutureExpiry,
            new[] { ProposalTestData.Voter1 });

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Proposal.Content");
    }

    [Fact]
    public void Create_TrimsTitle()
    {
        var proposal = ProposalTestData.CreateValid(title: "  Fix deploy  ");
        proposal.Title.Should().Be("Fix deploy");
    }
}
