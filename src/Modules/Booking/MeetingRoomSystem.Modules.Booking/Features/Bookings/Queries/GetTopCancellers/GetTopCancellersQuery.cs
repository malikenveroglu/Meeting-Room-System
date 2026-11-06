using MediatR;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetTopCancellers
{
    public record GetTopCancellersQuery(
        DateTime? From = null,
        DateTime? To = null,
        int Top = 10) : IRequest<List<CancellerItem>>;

    public record CancellerItem(string OrganiserId, string OrganiserName, int CancelledCount);
}