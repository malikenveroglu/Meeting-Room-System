using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Shared.Exceptions;
using BookingEntity = MeetingRoomSystem.Modules.Booking.Entities.Booking;
using Microsoft.EntityFrameworkCore;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries
{
    public static class BookingEventExtensions
    {
        public static IQueryable<BookingEntity> ExcludeEventHalls(this IQueryable<BookingEntity> query, IBookingsDbContext context) =>
            query.Where(b => !context.Events.Any(e => e.HallBookingId == b.Id));

        public static async Task EnsureNotEventHallAsync(this IBookingsDbContext context, long bookingId, CancellationToken ct)
        {
            if (await context.Events.AnyAsync(e => e.HallBookingId == bookingId, ct))
                throw new ConflictException("Bu bron tədbirə məxsusdur. Onu Tədbirlər bölməsindən idarə edin.");
        }
    }
}
