using MediatR;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetBookingStats;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetRevenueTrend;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetRoomsPerformance;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetTopOrganisers;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetTopCancellers;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetCancellationTrend;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetRoomCancellations;

namespace MeetingRoomSystem.Modules.Analytics.Features.Dashboard.Queries.GetDashboard
{
    public record GetDashboardQuery(
        DateTime? From = null,
        DateTime? To = null,
        RevenueGroupBy GroupBy = RevenueGroupBy.Day,
        int TopRoomsCount = 5,
        int TopOrganisersCount = 5,
        int TopCancellersCount = 5) : IRequest<DashboardResponse>;

    public record DashboardResponse(
        BookingStatsResponse Summary,
        GetRevenueTrendResponse RevenueTrend,
        List<RoomPerformanceItem> TopRooms,
        List<OrganiserPerformanceItem> TopOrganisers,
        List<CancellerItem> TopCancellers,
        List<CancellationPoint> CancellationTrend,
        List<RoomCancellationItem> RoomCancellations);
}