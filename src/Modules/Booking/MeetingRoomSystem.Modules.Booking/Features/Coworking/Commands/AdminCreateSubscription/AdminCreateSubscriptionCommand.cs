using MediatR;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking;

namespace MeetingRoomSystem.Modules.Booking.Features.Coworking.Commands.AdminCreateSubscription
{
    public record AdminCreateSubscriptionRequest(long RoomId, string UserId, int Months, DateTime StartDate, string PaymentMethod);

    public record AdminCreateSubscriptionCommand(
        long RoomId,
        string UserId,
        int Months,
        DateTime StartDate,
        string PaymentMethod) : IRequest<BookingResponse>;
}
