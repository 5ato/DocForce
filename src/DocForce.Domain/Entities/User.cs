using DocForce.Domain.Common;
using DocForce.Domain.Errors.Domain;
using DocForce.Share;

namespace DocForce.Domain.Entities;

public class User : BaseAuditableEntity
{
    public string Username { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;

    public IList<RefreshToken> RefreshTokens { get; private set; } = [];
    public IList<Community> OwnedCommunities { get; private set; } = [];
    public IList<Member> Memberships { get; private set; } = [];
    public IList<Document> OwnedDocuments { get; private set; } = [];
    public IList<VersionDocument> AuthoredVersions { get; private set; } = [];
    public IList<Proposal> AuthoredProposals { get; private set; } = [];
    public IList<ProposalVote> Votes { get; private set; } = [];

    private User() { }
    private User(string username, string passwordHash)
    {
        Id = Guid.CreateVersion7();
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;

        Username = username;
        PasswordHash = passwordHash;
    }

    public Result SetUsername(string username)
    {
        if (string.IsNullOrEmpty(username))
            return Result.Failure(UserError.NameRequired());

        if (username.Length > Constants.UsernameMaxLength)
            return Result.Failure(UserError.UsernameTooLong());

        if (username.Length < Constants.UsernameMinLength)
            return Result.Failure(UserError.UsernameTooShort());

        Username = username;
        UpdatedAt = DateTime.UtcNow;

        return Result.Success();
    }

    public static Result<User> Create(string username, string passwordHash)
    {
        if (string.IsNullOrEmpty(username))
            return Result.Failure<User>(UserError.NameRequired());

        if (username.Length > Constants.UsernameMaxLength)
            return Result.Failure<User>(UserError.UsernameTooLong());

        if (username.Length < Constants.UsernameMinLength)
            return Result.Failure<User>(UserError.UsernameTooShort());

        return new User(username, passwordHash);
    }
}
