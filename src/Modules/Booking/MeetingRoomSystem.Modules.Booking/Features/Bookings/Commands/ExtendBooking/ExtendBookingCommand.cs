using MediatR;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.ExtendBooking
{
    public record ExtendBookingRequest(DateTime NewEndTime);

    public record ExtendBookingCommand(
        long BookingId,
        DateTime NewEndTime,
        string UserId,
        string UserName) : IRequest<BookingResponse>;
}
