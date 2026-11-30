using DocForce.Application.Features.User.Commands;
using DocForce.Share;
using FluentValidation;

namespace DocForce.Application.Validators.User;

public class ChangeUserCommandValidator : AbstractValidator<ChangeUserCommand>
{
    public ChangeUserCommandValidator()
    {
        RuleFor(u => u.Username)
            .NotEmpty()
            .MaximumLength(Constants.UsernameMaxLength)
            .MinimumLength(Constants.UsernameMinLength);

        // Можно добавить ещё поля, но в рамках MVP пока что Username только
    }
}
