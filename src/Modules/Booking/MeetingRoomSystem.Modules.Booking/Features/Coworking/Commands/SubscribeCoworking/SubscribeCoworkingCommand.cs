using MediatR;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking;

namespace MeetingRoomSystem.Modules.Booking.Features.Coworking.Commands.SubscribeCoworking
{
    public record SubscribeCoworkingRequest(long RoomId, int Months, DateTime StartDate);

    public record SubscribeCoworkingCommand(
        long RoomId,
        int Months,
        DateTime StartDate,
        string UserId,
        string UserName) : IRequest<BookingResponse>;
}
