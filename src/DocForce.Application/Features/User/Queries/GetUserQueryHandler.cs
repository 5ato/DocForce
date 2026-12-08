using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.DTOs.User;
using DocForce.Application.Interfaces.Services;
using DocForce.Domain.Common;
using DocForce.Domain.Common.Errors;

namespace DocForce.Application.Features.User.Queries;

public record GetUserQuery(
    Guid UserId) : IRequest<Result<UserDTO>>;

public class GetUserQueryHandler : IRequestHandler<GetUserQuery, Result<UserDTO>>
{
    private readonly IReadUserService _readUserService;

    public GetUserQueryHandler(IReadUserService readUserService)
    {
        _readUserService = readUserService;
    }

    public async ValueTask<Result<UserDTO>> Handle(GetUserQuery request, CancellationToken cancellationToken = default)
    {
        var user = await _readUserService.GetByIdAsync(request.UserId, cancellationToken);
        if (user == null)
            return Result.Failure<UserDTO>(new NotFoundError("User.NotFound", "User not founded"));

        return user;
    }
}
