using MediatR;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetRoomCalendar
{
    public record GetRoomCalendarQuery(
        long RoomId,
        DateTime From,
        DateTime To) : IRequest<List<BookingResponse>>;
}