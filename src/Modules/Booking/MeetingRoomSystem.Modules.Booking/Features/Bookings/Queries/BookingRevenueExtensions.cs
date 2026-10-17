using MeetingRoomSystem.Modules.Booking.Entities;
using BookingEntity = MeetingRoomSystem.Modules.Booking.Entities.Booking;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries
{
    public static class BookingRevenueExtensions
    {
        public static IQueryable<BookingEntity> WhereRevenue(this IQueryable<BookingEntity> query) =>
            query.Where(b => b.Status == BookingStatus.Confirmed
                || (b.Status == BookingStatus.Cancelled && b.PaymentStatus == BookingPaymentStatus.Forfeited));
    }
}
