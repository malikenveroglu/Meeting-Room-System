using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Modules.Booking.Services;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CancelUpcomingByOrganiser
{
    public class CancelUpcomingByOrganiserHandler
        : IRequestHandler<CancelUpcomingByOrganiserCommand, CancelUpcomingByOrganiserResponse>
    {
        private readonly IBookingsDbContext _context;
        private readonly IBookingNotifier _notifier;

        public CancelUpcomingByOrganiserHandler(IBookingsDbContext context, IBookingNotifier notifier)
        {
            _context = context;
            _notifier = notifier;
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

            var bookings = await _context.Bookings
                .Where(b => b.OrganiserId == request.OrganiserId
                            && (b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.Pending)
                            && b.StartTime > nowBaku)
                .ToListAsync(cancellationToken);

            foreach (var booking in bookings)
            {
                booking.Status = BookingStatus.Cancelled;
                booking.RejectionReason = reason;
                booking.UpdatedAt = DateTime.UtcNow;
            }

            if (bookings.Count > 0)
            {
                await _context.SaveChangesAsync(cancellationToken);
                await _notifier.BulkCancelledAsync(request.OrganiserId, bookings, reason);
            }

            return new CancelUpcomingByOrganiserResponse(bookings.Count);
        }
    }
}