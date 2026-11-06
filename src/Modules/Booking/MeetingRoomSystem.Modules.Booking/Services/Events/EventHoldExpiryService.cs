using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace MeetingRoomSystem.Modules.Booking.Services.Events
{
    internal class EventHoldExpiryService : BackgroundService
    {
        private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<EventHoldExpiryService> _logger;

        public EventHoldExpiryService(IServiceScopeFactory scopeFactory, ILogger<EventHoldExpiryService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(Interval, stoppingToken);

                    using var scope = _scopeFactory.CreateScope();
                    var events = scope.ServiceProvider.GetRequiredService<IEventService>();
                    var released = await events.ReleaseExpiredHoldsAsync(null, stoppingToken);
                    if (released > 0)
                        _logger.LogInformation("Vaxtı bitmiş {Count} bilet sifarişi azad edildi.", released);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Bilet sifarişlərinin müddət yoxlaması uğursuz oldu.");
                }
            }
        }
    }
}
