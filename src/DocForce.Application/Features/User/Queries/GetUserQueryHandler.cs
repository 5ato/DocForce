using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.DTOs.User;
using DocForce.Application.Interfaces.Repositories;
using DocForce.Domain.Common;
using DocForce.Domain.Errors.Common;

namespace DocForce.Application.Features.User.Queries;

public record GetUserQuery(
    Guid UserId) : IRequest<Result<UserDTO>>;

public class GetUserQueryHandler : IRequestHandler<GetUserQuery, Result<UserDTO>>
{
    private readonly IUserRepository _userRepository;

    public GetUserQueryHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async ValueTask<Result<UserDTO>> Handle(GetUserQuery request, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetById(request.UserId);
        if (user == null)
            return Result.Failure<UserDTO>(new NotFoundError("User.NotFound", "User not founded"));

        return new UserDTO(user.Id, user.Username, user.CreatedAt);
    }
}
