using DocForce.Application.Features.Community.Commands;
using DocForce.Share;
using FluentValidation;

namespace DocForce.Application.Validators.Community;

public class ChangeCommunityCommandValidator : AbstractValidator<ChangeCommunityCommand>
{
    public ChangeCommunityCommandValidator()
    {
        RuleFor(c => c.Name)
            .MaximumLength(Constants.CommunityNameMaxLength)
            .MinimumLength(Constants.CommunityNameMinLength);
    }
}
