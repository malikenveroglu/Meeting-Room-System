using MediatR;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetCustomerStats
{
    public record GetCustomerStatsQuery(IReadOnlyList<string> OrganiserIds) : IRequest<List<CustomerStatsItem>>;

    public record CustomerStatsItem(
        string OrganiserId,
        int TotalBookings,
        int ConfirmedCount,
        int CancelledCount,
        int UpcomingCount,
        decimal TotalSpent,
        int RejectedCount = 0);
}