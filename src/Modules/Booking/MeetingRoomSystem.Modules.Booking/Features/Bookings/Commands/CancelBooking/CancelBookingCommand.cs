using MediatR;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CancelBooking
{
    public record CancelBookingCommand(long Id, string CurrentUserId, bool IsAdmin) : IRequest<CancelBookingResponse>;

    public record CancelBookingResponse(bool Success);
}