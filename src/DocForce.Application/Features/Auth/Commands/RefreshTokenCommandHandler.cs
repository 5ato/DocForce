using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.DTOs.Auth;
using DocForce.Application.Interfaces;
using DocForce.Application.Interfaces.Services;
using DocForce.Domain.Common;
using DocForce.Domain.Common.Errors;
using DocForce.Domain.Users;

namespace DocForce.Application.Features.Auth.Commands;

public record RefreshTokenCommand(
    string RawRefreshToken) : IRequest<Result<TokenResponse>>;

public class RefreshTokenCommandHandler : IRequestHandler<RefreshTokenCommand, Result<TokenResponse>>
{
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IJwtTokenService _jwtTokenService;

    public RefreshTokenCommandHandler(
        IUserRepository userRepository,
        IUnitOfWork unitOfWork,
        IJwtTokenService jwtTokenService)
    {
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
        _jwtTokenService = jwtTokenService;
    }
    public async ValueTask<Result<TokenResponse>> Handle(RefreshTokenCommand request, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByRefreshToken(request.RawRefreshToken, cancellationToken);
        if (user == null)
            return Result.Failure<TokenResponse>(new UnauthorizedError("RefreshToken.Unauthorized", "Invalid refresh token"));

        var revokeTokenResult = user.RevokeRefreshToken(request.RawRefreshToken);
        if (revokeTokenResult.IsFailure)
            return Result.Failure<TokenResponse>(revokeTokenResult.Error!);

        var newAccessToken = _jwtTokenService.GenerateAccessToken(user);
        var newRefreshToken = _jwtTokenService.GenerateRefreshToken(user.Id);

        user.AddRefreshToken(newRefreshToken);

        await _unitOfWork.SaveEntitiesAsync(cancellationToken);

        return new TokenResponse(newAccessToken, newRefreshToken.Token);
    }
}
