using MediatR;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking;

namespace MeetingRoomSystem.Modules.Booking.Features.Coworking.Commands.FreezeSubscription
{
    public record FreezeSubscriptionCommand(long BookingId, string UserId, bool IsAdmin) : IRequest<BookingResponse>;
}
