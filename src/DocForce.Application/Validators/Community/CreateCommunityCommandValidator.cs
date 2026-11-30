using DocForce.Application.Features.Community.Commands;
using DocForce.Share;
using FluentValidation;

namespace DocForce.Application.Validators.Community;

public class CreateCommunityCommandValidator : AbstractValidator<CreateCommunityCommand>
{
    public CreateCommunityCommandValidator()
    {
        RuleFor(c => c.Name)
            .NotEmpty()
            .MaximumLength(Constants.CommunityNameMaxLength)
            .MinimumLength(Constants.CommunityNameMinLength);

        RuleFor(c => c.OwnerId)
            .NotEmpty();
    }
}
