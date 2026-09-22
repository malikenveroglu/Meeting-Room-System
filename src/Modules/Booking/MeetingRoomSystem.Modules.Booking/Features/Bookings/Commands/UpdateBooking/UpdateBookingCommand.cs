using MediatR;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.UpdateBooking
{
    public record UpdateBookingRequest(
        string Title,
        DateTime StartTime,
        DateTime EndTime);

    public record UpdateBookingCommand(
        long Id,
        string Title,
        DateTime StartTime,
        DateTime EndTime,
        string CurrentUserId,
        bool IsAdmin) : IRequest<BookingResponse>;
}