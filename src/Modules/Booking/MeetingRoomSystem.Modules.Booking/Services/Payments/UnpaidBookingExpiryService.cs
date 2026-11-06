using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Modules.Booking.Services;

namespace MeetingRoomSystem.Modules.Booking.Services.Payments
{
    internal class UnpaidBookingExpiryService : BackgroundService
    {
        private static readonly TimeSpan StartupDelay = TimeSpan.FromSeconds(20);
        private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<UnpaidBookingExpiryService> _logger;

        public UnpaidBookingExpiryService(IServiceScopeFactory scopeFactory, ILogger<UnpaidBookingExpiryService> logger)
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
                    await ExpireAsync(stoppingToken);
                    await Task.Delay(Interval, stoppingToken);
                }
            }
            catch (OperationCanceledException)
            { }
        }

        private async Task ExpireChangesAsync(IBookingsDbContext db, IBookingNotifier notifier, CancellationToken ct)
        {
            var now = DateTime.UtcNow;
            var bakuNow = BakuClock.Now;

            var stale = await db.Bookings
                .Where(b => b.ChangeStatus != null
                         && ((b.ChangeStatus == BookingChangeStatus.AwaitingPayment && b.ChangeDueAt != null && b.ChangeDueAt < now)
                             || (b.ChangeStatus == BookingChangeStatus.Requested
                                 && (b.StartTime <= bakuNow || b.ChangeStartTime <= bakuNow))))
                .ToListAsync(ct);

            if (stale.Count == 0) return;

            var ids = stale.Select(b => b.Id).ToList();
            var openPayments = await db.Payments
                .Where(p => ids.Contains(p.BookingId) && p.Status == PaymentState.Pending)
                .ToListAsync(ct);

            foreach (var p in openPayments)
            {
                p.Status = PaymentState.Failed;
                p.FailureReason = "Əlavə ödəniş müddəti bitdi.";
            }

            var reasons = new Dictionary<long, string>();
            var topUpExpired = new HashSet<long>();
            foreach (var booking in stale)
            {
                if (booking.ChangeStatus == BookingChangeStatus.AwaitingPayment)
                    topUpExpired.Add(booking.Id);

                reasons[booking.Id] = booking.ChangeStatus == BookingChangeStatus.AwaitingPayment
                    ? "Əlavə ödəniş müddətində edilmədi. Bron köhnə halında qalır."
                    : "Dəyişiklik sorğusunun vaxtı keçdi. Bron köhnə halında qalır.";

                BookingChangeRules.Clear(booking);
            }

            await db.SaveChangesAsync(ct);

            foreach (var booking in stale)
            {
                await notifier.ChangeClosedAsync(booking, reasons[booking.Id]);

                if (topUpExpired.Contains(booking.Id))
                    await notifier.CustomerActionAsync(booking, "Əlavə ödəniş vaxtında edilmədi", reasons[booking.Id]);
            }

            _logger.LogInformation("Müddəti bitən {Count} dəyişiklik sorğusu bağlandı.", stale.Count);
        }

        private async Task ExpireAsync(CancellationToken ct)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<IBookingsDbContext>();
                var notifier = scope.ServiceProvider.GetRequiredService<IBookingNotifier>();

                await ExpireChangesAsync(db, notifier, ct);

                var now = DateTime.UtcNow;
                var expired = await db.Bookings
                    .Where(b => b.Status == BookingStatus.AwaitingPayment
                             && b.PaymentDueAt != null
                             && b.PaymentDueAt < now)
                    .ToListAsync(ct);

                if (expired.Count == 0) return;

                var ids = expired.Select(b => b.Id).ToList();
                var openPayments = await db.Payments
                    .Where(p => ids.Contains(p.BookingId) && p.Status == PaymentState.Pending)
                    .ToListAsync(ct);

                foreach (var p in openPayments)
                {
                    p.Status = PaymentState.Failed;
                    p.FailureReason = "Ödəniş müddəti bitdi.";
                }

                foreach (var booking in expired)
                {
                    booking.Status = BookingStatus.PaymentExpired;
                    booking.PaymentDueAt = null;
                    booking.RejectionReason = "Ödəniş müddətində edilmədi.";
                    booking.UpdatedAt = now;
                }

                await db.SaveChangesAsync(ct);

                foreach (var booking in expired)
                    await notifier.PaymentExpiredAsync(booking);

                _logger.LogInformation("Ödəniş müddəti bitən {Count} bron ləğv edildi.", expired.Count);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ödənişsiz bronların ləğvi alınmadı.");
            }
        }
    }
}
