namespace MeetingRoomSystem.Web.Models
{
    public record RoomStatDto(string RoomName, int BookingCount);
    public record FloorStatDto(string FloorName, int BookingCount);
    public record OrganiserStatDto(string OrganiserName, int BookingCount);

    public record BookingStatsDto(
        int TotalBookings,
        int ConfirmedCount,
        int CancelledCount,
        double CancellationRatePercent,
        int TodayBookingsCount,
        int UpcomingBookingsCount,
        int TotalParticipants,
        decimal TotalRevenue,
        decimal AverageBookingPrice,
        RoomStatDto? MostBookedRoom,
        FloorStatDto? BusiestFloor,
        OrganiserStatDto? TopOrganiser);

    public record RevenuePointDto(DateTime PeriodStart, int BookingCount, decimal Revenue);
    public record RevenueTrendDto(List<RevenuePointDto> Points, decimal TotalRevenue);

    public record DashboardSummaryDto(BookingStatsDto Summary, RevenueTrendDto? RevenueTrend);
}