using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Shared.Contracts;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.CheckRoomHasActiveBookings
{
    public class CheckRoomHasActiveBookingsHandler : IRequestHandler<CheckRoomHasActiveBookingsQuery, bool>
    {
        private readonly IBookingsDbContext _context;

        public CheckRoomHasActiveBookingsHandler(IBookingsDbContext context)
        {
            _context = context;
        }

        public async Task<bool> Handle(CheckRoomHasActiveBookingsQuery request, CancellationToken cancellationToken)
        {
            var bakuZone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Baku");
            var nowBaku = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, bakuZone);

            return await _context.Bookings.AnyAsync(b =>
                b.RoomId == request.RoomId &&
                (b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.AwaitingPayment) &&
                b.EndTime >= nowBaku,
                cancellationToken);
        }
    }
}