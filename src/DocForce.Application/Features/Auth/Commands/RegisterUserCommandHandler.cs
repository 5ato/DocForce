using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.DTOs.Auth;
using DocForce.Application.Interfaces;
using DocForce.Application.Interfaces.Services;
using DocForce.Domain.Common;
using DocForce.Domain.Common.Errors;
using DocForce.Domain.Users;

namespace DocForce.Application.Features.Auth.Commands;

public record RegisterUserCommand(
    string Username,
    string Password,
    string ConfirmPassword) : IRequest<Result<TokenResponse>>;

public class RegisterUserCommandHandler : IRequestHandler<RegisterUserCommand, Result<TokenResponse>>
{
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenService _jwtTokenService;

    public RegisterUserCommandHandler(
        IUserRepository userRepository, 
        IUnitOfWork unitOfWork,
        IPasswordHasher passwordHasher,
        IJwtTokenService jwtTokenService)
    {
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
    }

    public async ValueTask<Result<TokenResponse>> Handle(RegisterUserCommand request, CancellationToken cancellationToken = default)
    {
        if (!request.Password.Equals(request.ConfirmPassword))
            return Result.Failure<TokenResponse>(UserError.NotSamePassword());

        if (await _userRepository.ExistByUsername(request.Username, cancellationToken))
            return Result.Failure<TokenResponse>(new ConflictError("User.Conflict", "Username is already in use"));

        var userResult = Domain.Users.User.Create(request.Username, _passwordHasher.HashPassword(request.Password));
        if (userResult.IsFailure)
            return Result.Failure<TokenResponse>(userResult.Error!);

        var user = userResult.Value;

        var accessToken = _jwtTokenService.GenerateAccessToken(user);
        var refreshToken = _jwtTokenService.GenerateRefreshToken(user.Id);

        var refreshAddResult = user.AddRefreshToken(refreshToken);
        if (refreshAddResult.IsFailure)
            return Result.Failure<TokenResponse>(refreshAddResult.Error!);

        await _userRepository.AddAsync(user, cancellationToken);
        await _unitOfWork.SaveEntitiesAsync(cancellationToken);

        return new TokenResponse(accessToken, refreshToken.Token);
    }
}
