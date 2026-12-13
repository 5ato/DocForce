using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.DTOs.Auth;
using DocForce.Application.Interfaces;
using DocForce.Application.Interfaces.Services;
using DocForce.Domain.Common;
using DocForce.Domain.Common.Errors;
using DocForce.Domain.Users;

namespace DocForce.Application.Features.Auth.Commands;

public record LoginUserCommand(
    string Username,
    string Password) : IRequest<Result<TokenResponse>>;

public class LoginUserCommandHandler : IRequestHandler<LoginUserCommand, Result<TokenResponse>>
{
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IPasswordHasher _passwordHasher;

    public LoginUserCommandHandler(
        IUserRepository userRepository,
        IUnitOfWork unitOfWork,
        IJwtTokenService jwtTokenService,
        IPasswordHasher passwordHasher)
    {
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
        _jwtTokenService = jwtTokenService;
        _passwordHasher = passwordHasher;
    }

    public async ValueTask<Result<TokenResponse>> Handle(
        LoginUserCommand request, 
        CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByUsername(request.Username, cancellationToken);

        if (user == null)
            return Result.Failure<TokenResponse>(new NotFoundError("User.NotFound", $"This user not found by this {request.Username} username"));

        var isUserPassword = _passwordHasher.VerifyPassword(request.Password, user.PasswordHash);
        if (!isUserPassword)
            return Result.Failure<TokenResponse>(new BadRequestError("User.BadRequest", $"Incorrect username or password"));

        var accessToken = _jwtTokenService.GenerateAccessToken(user);
        var refreshToken = _jwtTokenService.GenerateRefreshToken(user.Id);

        var addRefreshResult = user.AddRefreshToken(refreshToken);
        if (addRefreshResult.IsFailure)
            return Result.Failure<TokenResponse>(addRefreshResult.Error!);

        await _unitOfWork.SaveEntitiesAsync(cancellationToken);

        return new TokenResponse(accessToken, refreshToken.Token);
    }
}
