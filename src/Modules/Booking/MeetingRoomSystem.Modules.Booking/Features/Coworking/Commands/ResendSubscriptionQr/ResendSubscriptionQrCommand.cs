using MediatR;

namespace MeetingRoomSystem.Modules.Booking.Features.Coworking.Commands.ResendSubscriptionQr
{
    public record ResendSubscriptionQrCommand(long BookingId) : IRequest<Unit>;
}
