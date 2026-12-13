using DocForce.Domain.Users;
using FluentAssertions;

namespace DocForce.UnitTests.Domain.Fixtures;

public static class UserTestData
{
    public const string ValidUsername = "alice";
    public const string ValidPasswordHash = "hash$bcrypt$...";

    public static User CreateValid(string username = ValidUsername)
    {
        var result = User.Create(username, ValidPasswordHash);
        result.IsSuccess.Should().BeTrue("валидный пользователь должен создаваться");
        return result.Value;
    }

    public static RefreshToken CreateValidToken(
        User user,
        string? rawToken = null,
        DateTime? expiresAt = null)
    {
        var token = new RefreshToken(
            rawToken ?? $"raw-{Guid.CreateVersion7()}",
            expiresAt ?? DateTime.UtcNow.AddDays(7),
            user.Id);

        user.AddRefreshToken(token).IsSuccess.Should().BeTrue();
        return token;
    }

    /// <summary>Токен с уже истёкшим сроком (создаётся с прошлым expiresAt — конструктор это позволяет).</summary>
    public static RefreshToken CreateExpiredToken(User user)
        => new($"expired-{Guid.CreateVersion7()}", DateTime.UtcNow.AddMilliseconds(50), user.Id);
}