namespace DocForce.Application.DTOs.User;

public record UserDTO(
    Guid Id,
    string Username,
    DateTime CreatedAt);

public record UpdateUserRequest(
    string? Username); // Можно будет добавить поля
