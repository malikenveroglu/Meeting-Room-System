using MediatR;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.ApproveBooking
{
    public record ApproveBookingCommand(long Id) : IRequest<BookingResponse>;
}