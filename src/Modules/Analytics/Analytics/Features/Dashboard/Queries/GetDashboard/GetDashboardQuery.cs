using MediatR;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetBookingStats;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetRevenueTrend;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetRoomsPerformance;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetTopOrganisers;

namespace MeetingRoomSystem.Modules.Analytics.Features.Dashboard.Queries.GetDashboard
{
    public record GetDashboardQuery(
        DateTime? From = null,
        DateTime? To = null,
        RevenueGroupBy GroupBy = RevenueGroupBy.Day,
        int TopRoomsCount = 5,
        int TopOrganisersCount = 5) : IRequest<DashboardResponse>;

    public record DashboardResponse(
        BookingStatsResponse Summary,
        GetRevenueTrendResponse RevenueTrend,
        List<RoomPerformanceItem> TopRooms,
        List<OrganiserPerformanceItem> TopOrganisers);
}