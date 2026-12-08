using DocForce.Infrastructure.Context;
using DocForce.Infrastructure.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DocForce.Infrastructure.Workers;

public class RefreshTokenCleaner(
    IServiceScopeFactory scopeFactory, 
    IOptions<JwtOption> options,
    ILogger<RefreshTokenCleaner> logger) : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory = scopeFactory;
    private readonly JwtOption _jwtOption = options.Value;
    private readonly ILogger<RefreshTokenCleaner> _logger = logger;

    protected async override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var timer = new PeriodicTimer(TimeSpan.FromHours(_jwtOption.CleanPeriodHours));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<ApplicationContext>();

                var now = DateTime.UtcNow;
                var revokedThreshold = now.AddDays(_jwtOption.RevokeThreshold);

                var deleted = await context.RefreshTokens
                    .Where(r => r.ExpiresAt < now ||
                        (r.RevokedAt != null && r.RevokedAt < revokedThreshold))
                    .ExecuteDeleteAsync(stoppingToken);

                _logger.LogInformation("Cleaned up {Count} expired/revoked refresh tokens.", deleted);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Refresh token cleanup iteration failed.");
            }
        }
    }
}
