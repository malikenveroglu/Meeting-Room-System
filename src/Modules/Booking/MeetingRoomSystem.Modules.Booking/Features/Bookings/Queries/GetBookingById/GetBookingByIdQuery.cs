using MediatR;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetBookingById
{
    public record GetBookingByIdQuery(
        long Id,
        string CurrentUserId,
        bool IsAdmin) : IRequest<BookingResponse>;
}