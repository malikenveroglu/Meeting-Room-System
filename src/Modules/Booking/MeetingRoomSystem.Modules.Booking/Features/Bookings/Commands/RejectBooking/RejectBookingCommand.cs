using MediatR;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.RejectBooking
{
    public record RejectBookingRequest(string Reason);

    public record RejectBookingCommand(long Id, string Reason) : IRequest<BookingResponse>;
}