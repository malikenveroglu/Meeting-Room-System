using MediatR;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetBookingsByDate
{
    public record GetBookingsByDateQuery(DateTime Date) : IRequest<List<BookingResponse>>;
}