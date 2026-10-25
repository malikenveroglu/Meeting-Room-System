using MediatR;
using Microsoft.Extensions.Logging;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Modules.Booking.Services;
using MeetingRoomSystem.Modules.Booking.Services.Payments;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CancelUpcomingByOrganiser
{
    public class CancelUpcomingByOrganiserHandler
        : IRequestHandler<CancelUpcomingByOrganiserCommand, CancelUpcomingByOrganiserResponse>
    {
        private readonly IBookingsDbContext _context;
        private readonly IBookingNotifier _notifier;
        private readonly IPaymentService _payments;
        private readonly ILogger<BusinessLog> _biz;

        public CancelUpcomingByOrganiserHandler(IBookingsDbContext context, IBookingNotifier notifier, IPaymentService payments, ILogger<BusinessLog> biz)
        {
            _biz = biz;
            _context = context;
            _notifier = notifier;
            _payments = payments;
        }

        public async Task<CancelUpcomingByOrganiserResponse> Handle(
            CancelUpcomingByOrganiserCommand request, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(request.OrganiserId))
                throw new ArgumentException("İstifadəçi ID-si boş ola bilməz.");

            if (string.IsNullOrWhiteSpace(request.Reason))
                throw new ArgumentException("Ləğv səbəbi tələb olunur.");

            var reason = request.Reason.Trim();
            if (reason.Length > 500)
                throw new ArgumentException("Ləğv səbəbi 500 simvoldan uzun ola bilməz.");

            var bakuZone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Baku");
            var nowBaku = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, bakuZone);

            var bookings = await _context.Bookings.ExcludeEventHalls(_context)
                .Where(b => b.OrganiserId == request.OrganiserId
                            && (b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.Pending || b.Status == BookingStatus.AwaitingPayment)
                            && b.StartTime > nowBaku)
                .ToListAsync(cancellationToken);

            var refunds = new List<(Entities.Booking Booking, PaymentRefundInfo Refund)>();

            foreach (var booking in bookings)
            {
                booking.Status = BookingStatus.Cancelled;
                booking.RejectionReason = reason;
                booking.PaymentDueAt = null;
                booking.UpdatedAt = DateTime.UtcNow;

                if (booking.ChangeStatus != null)
                {
                    BookingChangeRules.Clear(booking);
                    await _payments.CancelOpenPaymentsAsync(booking.Id, "Bron ləğv edildi.", cancellationToken);
                }

                var refund = await _payments.ProcessRefundAsync(booking, fullRefund: true, cancellationToken);
                if (refund.Outcome != PaymentRefundOutcome.None)
                    refunds.Add((booking, refund));
            }

            if (bookings.Count > 0)
            {
                await _context.SaveChangesAsync(cancellationToken);

                _biz.LogInformation("Gələcək bronlar toplu ləğv edildi: istifadəçi {OrganiserId}, {Count} bron ({Codes}), səbəb: {Reason}",
                    request.OrganiserId, bookings.Count, string.Join(", ", bookings.Select(b => b.Code ?? b.Id.ToString())), reason);

                await _notifier.BulkCancelledAsync(request.OrganiserId, bookings, reason);

                foreach (var (booking, refund) in refunds)
                    await _notifier.PaymentRefundAsync(booking, refund);
            }

            return new CancelUpcomingByOrganiserResponse(bookings.Count);
        }
    }
}