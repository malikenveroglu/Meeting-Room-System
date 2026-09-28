using MediatR;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetTopOrganisers
{
    public record GetTopOrganisersQuery(
        DateTime? From = null,
        DateTime? To = null,
        int Top = 10) : IRequest<List<OrganiserPerformanceItem>>;

    public record OrganiserPerformanceItem(string OrganiserId, string OrganiserName, int BookingCount, decimal TotalSpent);
}