using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MeetingRoomSystem.Modules.Booking.Data;

namespace MeetingRoomSystem.Modules.Booking.Services.Notifications
{
    internal class NotificationCleanupService : BackgroundService
    {
        private const int ReadRetentionDays = 30;
        private const int UnreadRetentionDays = 90;
        private static readonly TimeSpan StartupDelay = TimeSpan.FromMinutes(2);
        private static readonly TimeSpan Interval = TimeSpan.FromHours(24);

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<NotificationCleanupService> _logger;

        public NotificationCleanupService(IServiceScopeFactory scopeFactory, ILogger<NotificationCleanupService> logger)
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
            { }
        }

        private async Task CleanAsync(CancellationToken ct)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<IBookingsDbContext>();

                var now = DateTime.UtcNow;
                var readCutoff = now.AddDays(-ReadRetentionDays);
                var unreadCutoff = now.AddDays(-UnreadRetentionDays);

                var removed = await db.Notifications
                    .Where(n => (n.IsRead && (n.ReadAt ?? n.CreatedAt) < readCutoff)
                             || (!n.IsRead && n.CreatedAt < unreadCutoff))
                    .ExecuteDeleteAsync(ct);

                if (removed > 0)
                    _logger.LogInformation("{Count} köhnə bildiriş silindi.", removed);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Köhnə bildirişlər silinə bilmədi.");
            }
        }
    }
}
