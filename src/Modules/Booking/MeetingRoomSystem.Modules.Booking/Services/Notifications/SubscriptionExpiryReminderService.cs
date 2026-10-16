using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;

namespace MeetingRoomSystem.Modules.Booking.Services.Notifications
{
    internal class SubscriptionExpiryReminderService : BackgroundService
    {
        private const int DaysBefore = 7;
        private static readonly TimeSpan StartupDelay = TimeSpan.FromSeconds(45);
        private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<SubscriptionExpiryReminderService> _logger;

        public SubscriptionExpiryReminderService(IServiceScopeFactory scopeFactory, ILogger<SubscriptionExpiryReminderService> logger)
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
                    await RemindAsync(stoppingToken);
                    await Task.Delay(Interval, stoppingToken);
                }
            }
            catch (OperationCanceledException)
            { }
        }

        private async Task RemindAsync(CancellationToken ct)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<IBookingsDbContext>();
                var notifications = scope.ServiceProvider.GetRequiredService<INotificationService>();

                var now = BakuClock.Now;
                var until = now.AddDays(DaysBefore);

                var ending = await db.Bookings.AsNoTracking()
                    .Where(b => b.Type == BookingType.Monthly
                             && b.Title.StartsWith(CoworkingSubscriptions.TitlePrefix)
                             && b.Status == BookingStatus.Confirmed
                             && b.PaymentStatus == BookingPaymentStatus.Paid
                             && b.EndTime > now
                             && b.EndTime <= until)
                    .ToListAsync(ct);

                var created = 0;
                foreach (var b in ending)
                {
                    var renewed = await db.Bookings.AnyAsync(x =>
                        x.Id != b.Id
                        && x.OrganiserId == b.OrganiserId
                        && x.RoomId == b.RoomId
                        && x.Type == BookingType.Monthly
                        && x.Title.StartsWith(CoworkingSubscriptions.TitlePrefix)
                        && (x.Status == BookingStatus.Pending || x.Status == BookingStatus.AwaitingPayment || x.Status == BookingStatus.Confirmed)
                        && x.StartTime >= b.EndTime.Date,
                        ct);
                    if (renewed) continue;

                    var months = (b.EndTime.Year - b.StartTime.Year) * 12 + b.EndTime.Month - b.StartTime.Month;
                    var lastDay = b.EndTime.AddDays(-1);
                    var url = $"/Coworking/Subscribe?plan={months}&start={b.EndTime:yyyy-MM-dd}";

                    await notifications.AddForUserAsync(
                        b.OrganiserId,
                        "Abunəliyiniz tezliklə bitir",
                        $"Coworking abunəliyiniz {lastDay:dd.MM.yyyy} tarixində bitir. Yeniləmək üçün basın.",
                        url,
                        $"sub-ending:{b.Id}",
                        ct);
                    created++;
                }

                if (created > 0)
                    _logger.LogInformation("{Count} abunəlik bitmə xatırlatması yaradıldı.", created);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Abunəlik bitmə xatırlatmaları yaradıla bilmədi.");
            }
        }
    }
}
