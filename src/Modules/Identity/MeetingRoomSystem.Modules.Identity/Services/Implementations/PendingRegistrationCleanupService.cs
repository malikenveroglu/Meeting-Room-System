using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MeetingRoomSystem.Modules.Identity.Data;

namespace MeetingRoomSystem.Modules.Identity.Services.Implementations
{
    /// <summary>Hər saat vaxtı bitmiş (təsdiqlənməmiş) gözləyən qeydiyyatları silir.</summary>
    internal class PendingRegistrationCleanupService : BackgroundService
    {
        private static readonly TimeSpan StartupDelay = TimeSpan.FromSeconds(30);
        private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<PendingRegistrationCleanupService> _logger;

        public PendingRegistrationCleanupService(
            IServiceScopeFactory scopeFactory,
            ILogger<PendingRegistrationCleanupService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                await Task.Delay(StartupDelay, stoppingToken);

                while (!stoppingToken.IsCancellationRequested)
                {
                    await CleanAsync(stoppingToken);
                    await Task.Delay(Interval, stoppingToken);
                }
            }
            catch (OperationCanceledException)
            {
                // Tətbiq dayanır
            }
        }

        private async Task CleanAsync(CancellationToken ct)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<IIdentityDbContext>();

                var now = DateTime.UtcNow;
                var deleted = await db.PendingRegistrations
                    .Where(p => p.ExpiresAt < now)
                    .ExecuteDeleteAsync(ct);

                if (deleted > 0)
                    _logger.LogInformation("Vaxtı bitmiş {Count} gözləyən qeydiyyat silindi.", deleted);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Gözləyən qeydiyyatların təmizlənməsi alınmadı.");
            }
        }
    }
}
