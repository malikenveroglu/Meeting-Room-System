using MediatR;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking;

namespace MeetingRoomSystem.Modules.Booking.Features.Coworking.Commands.UpgradeSubscription
{
    public record UpgradeSubscriptionRequest(int Months);

    public record UpgradeSubscriptionCommand(long BookingId, int Months, string UserId) : IRequest<BookingResponse>;
}
