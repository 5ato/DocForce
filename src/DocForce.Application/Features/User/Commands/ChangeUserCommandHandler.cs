using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.Interfaces;
using DocForce.Application.Interfaces.Repositories;
using DocForce.Domain.Common;
using DocForce.Domain.Errors.Common;

namespace DocForce.Application.Features.User.Commands;

public record ChangeUserCommand(
    Guid UserId,
    string? Username) : IRequest<Result>;

public class ChangeUserCommandHandler : IRequestHandler<ChangeUserCommand, Result>
{
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ChangeUserCommandHandler(
        IUserRepository userRepository,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
    }

    public async ValueTask<Result> Handle(ChangeUserCommand request, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetById(request.UserId, cancellationToken);
        if (user == null)
            return Result.Failure(new NotFoundError("User.NotFound", "User not found"));

        Result? setUsernameResult = null;
        if (request.Username != null)
            setUsernameResult = user.SetUsername(request.Username);

        if (setUsernameResult != null && setUsernameResult.IsFailure)
            return setUsernameResult;

        // Тут по идеи можно ещё добавить поля на patch обновление, но в рамках MVP только Username

        await _unitOfWork.SaveEntitiesAsync(cancellationToken);
        return Result.Success();
    }
}
