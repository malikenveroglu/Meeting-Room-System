using MediatR;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CancelUpcomingByOrganiser
{
    public record CancelUpcomingRequest(string Reason);

    public record CancelUpcomingByOrganiserCommand(string OrganiserId, string Reason) : IRequest<CancelUpcomingByOrganiserResponse>;

    public record CancelUpcomingByOrganiserResponse(int CancelledCount);
}