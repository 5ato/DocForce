using DocForce.Application.Features.Proposals.Commands;
using DocForce.Share;
using FluentValidation;

namespace DocForce.Application.Validators.Proposals;

public class CreateProposalCommandValidator : AbstractValidator<CreateProposalCommand>
{
    public CreateProposalCommandValidator()
    {
        RuleFor(p => p.Content)
            .NotNull()
            .MaximumLength(Constants.DocumentVersionContentMaxLength);

        RuleFor(p => p.ExpiresAt)
            .NotEmpty()
            .Must(e => e > DateTime.UtcNow);

        RuleFor(p => p.Title)
            .NotEmpty()
            .MaximumLength(Constants.DocumentVersionTitleMaxLength)
            .MinimumLength(Constants.DocumentVersionTitleMinLength);
    }
}
