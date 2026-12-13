using DocForce.Domain.Proposals;
using FluentAssertions;

namespace DocForce.UnitTests.Domain.Fixtures;

public static class ProposalTestData
{
    public static readonly Guid DocumentId = Guid.CreateVersion7();
    public static readonly Guid BaseVersionId = Guid.CreateVersion7();
    public static readonly Guid AuthorId = Guid.CreateVersion7();
    public static readonly Guid Voter1 = Guid.CreateVersion7();
    public static readonly Guid Voter2 = Guid.CreateVersion7();
    public static readonly Guid Voter3 = Guid.CreateVersion7();

    public const string ValidTitle = "Fix deploy guide";
    public const string ValidContent = "# Deploy\nNew instructions...";

    public static DateTime FutureExpiry => DateTime.UtcNow.AddDays(1);

    public static Proposal CreateValid(
        IReadOnlyList<Guid>? voterIds = null,
        Guid? authorId = null,
        Guid? documentId = null,
        Guid? baseVersionId = null,
        string title = ValidTitle,
        string content = ValidContent,
        DateTime? expiresAt = null,
        string? description = "fix typo")
    {
        var result = Proposal.Create(
            documentId ?? DocumentId,
            baseVersionId ?? BaseVersionId,
            authorId ?? AuthorId,
            title,
            content,
            expiresAt ?? FutureExpiry,
            voterIds ?? new[] { Voter1, Voter2, Voter3 },
            description);

        result.IsSuccess.Should().BeTrue("валидное предложение должно создаваться");
        return result.Value;
    }

    /// <summary>Предложение, у которого истёк срок (обход Create через короткий ExpiresAt + ожидание).</summary>
    public static Proposal CreateExpired(IReadOnlyList<Guid>? voterIds = null)
    {
        var proposal = CreateValid(
            voterIds: voterIds,
            expiresAt: DateTime.UtcNow.AddMilliseconds(50));
        Thread.Sleep(100);
        return proposal;
    }

    public static ProposalVote VoteOf(this Proposal p, Guid userId)
        => p.Votes.Single(v => v.UserId == userId);
}
