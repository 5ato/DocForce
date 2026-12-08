using DocForce.Application.Features.Invitations.Commands;
using FluentValidation;

namespace DocForce.Application.Validators.Invitation;

public class CreateInvitationCommandValidator : AbstractValidator<CreateInvitationCommand>
{
    public CreateInvitationCommandValidator()
    {
        RuleFor(i => i.ExpiresAt)
            .Must(expiresAt => expiresAt == null || expiresAt > DateTime.UtcNow);
    }
}
