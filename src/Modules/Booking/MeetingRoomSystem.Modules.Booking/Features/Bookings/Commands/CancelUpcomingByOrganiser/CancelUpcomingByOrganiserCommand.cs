using MediatR;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CancelUpcomingByOrganiser
{
    public record CancelUpcomingByOrganiserCommand(string OrganiserId) : IRequest<CancelUpcomingByOrganiserResponse>;

    public record CancelUpcomingByOrganiserResponse(int CancelledCount);
}