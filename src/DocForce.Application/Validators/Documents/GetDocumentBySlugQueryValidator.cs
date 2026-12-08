using DocForce.Application.Features.Documents.Queries;
using DocForce.Domain.Documents;
using FluentValidation;

namespace DocForce.Application.Validators.Documents;

public class GetDocumentBySlugQueryValidator : AbstractValidator<GetDocumentBySlugQuery>
{
    public GetDocumentBySlugQueryValidator()
    {
        RuleFor(d => d.Slug)
            .NotEmpty()
            .Must(s => Document.SlugRegex.IsMatch(s.Trim().ToLowerInvariant()));
    }
}
