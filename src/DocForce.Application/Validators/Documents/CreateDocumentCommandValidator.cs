using DocForce.Application.Features.Documents.Commands;
using DocForce.Domain.Documents;
using DocForce.Share;
using FluentValidation;

namespace DocForce.Application.Validators.Documents;

public class CreateDocumentCommandValidator : AbstractValidator<CreateDocumentCommand>
{
    public CreateDocumentCommandValidator()
    {
        RuleFor(d => d.Content)
            .NotNull()
            .MaximumLength(Constants.DocumentVersionContentMaxLength);

        RuleFor(d => d.Slug)
            .NotEmpty()
            .Must(s => Document.SlugRegex.IsMatch(s.Trim().ToLowerInvariant()))
            .MaximumLength(Constants.DocumentSlugMaxLength);

        RuleFor(d => d.Title)
            .NotEmpty()
            .MaximumLength(Constants.DocumentVersionTitleMaxLength)
            .MinimumLength(Constants.DocumentVersionTitleMinLength);
    }
}
