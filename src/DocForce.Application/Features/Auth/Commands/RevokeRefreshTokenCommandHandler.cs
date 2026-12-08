using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.Interfaces;
using DocForce.Domain.Common;
using DocForce.Domain.Common.Errors;
using DocForce.Domain.Users;

namespace DocForce.Application.Features.Auth.Commands;

public record RevokeRefreshTokenCommand(
    string RawRefreshToken) : IRequest<Result>;

public class RevokeRefreshTokenCommandHandler : IRequestHandler<RevokeRefreshTokenCommand, Result>
{
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;

    public RevokeRefreshTokenCommandHandler(
        IUserRepository userRepository,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
    }

    public async ValueTask<Result> Handle(RevokeRefreshTokenCommand request, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByRefreshToken(request.RawRefreshToken, cancellationToken);

        if (user == null)
            return Result.Failure(new UnauthorizedError("RefreshToken.Unauthorized", "Invalid refresh token"));

        var revokeRefreshTokenResult = user.RevokeRefreshToken(request.RawRefreshToken);
        if (revokeRefreshTokenResult.IsFailure)
            return revokeRefreshTokenResult;

        await _unitOfWork.SaveEntitiesAsync(cancellationToken);

        return Result.Success();
    }
}
