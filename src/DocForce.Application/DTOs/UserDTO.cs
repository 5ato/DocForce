namespace DocForce.Application.DTOs;

public sealed record UserProfileDTO(
    Guid Id,
    string Username,
    DateTime CreatedAt);

public record UpdateUserRequest(
    string? Username); // Можно будет добавить поля
