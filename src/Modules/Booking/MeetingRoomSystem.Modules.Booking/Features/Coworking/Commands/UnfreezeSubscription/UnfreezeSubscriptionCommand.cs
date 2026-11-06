using MediatR;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking;

namespace MeetingRoomSystem.Modules.Booking.Features.Coworking.Commands.UnfreezeSubscription
{
    public record UnfreezeSubscriptionCommand(long BookingId, string UserId, bool IsAdmin) : IRequest<BookingResponse>;
}
