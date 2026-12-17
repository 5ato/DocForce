using DocForce.Domain.Common;

namespace DocForce.Domain.Invitations;

public class InvitationError : BaseError
{
    public InvitationError(string code, string description, ErrorType errorType) : base(code, description, errorType)
    {
    }

    public static InvitationError TokenGone() => new(
        "Invitation.Expired",
        "This token is already expired",
        ErrorType.Gone);

    public static InvitationError AlreadyMember() => new(
        "Invitation.Already.Member",
        "This user already member for community",
        ErrorType.Conflict);

    public static InvitationError NotValid() => new(
        "Invitation.NotValid",
        "State of Invitation is not valid",
        ErrorType.BadRequest);

    public static InvitationError IncorrectExpiresAt() => new (
        "Invitation.ExpiresAt",
        "ExpiresAt must be greater than now",
        ErrorType.BadRequest);

    public static InvitationError IncorrectMaxUses() => new(
        "Invitation.MaxUses",
        "MaxUses must be greater than 0",
        ErrorType.BadRequest);
}
