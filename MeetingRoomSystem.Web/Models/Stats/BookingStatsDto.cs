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
        OrganiserStatDto? TopOrganiser,
        int RejectedCount = 0,
        int PaymentExpiredCount = 0,
        int AwaitingPaymentCount = 0,
        decimal AwaitingPaymentAmount = 0,
        int RefundedCount = 0,
        decimal RefundedAmount = 0,
        int RefundPendingCount = 0,
        decimal RefundPendingAmount = 0,
        int ForfeitedCount = 0,
        decimal ForfeitedAmount = 0,
        int PendingCount = 0,
        int PendingChangeRefundCount = 0,
        decimal PendingChangeRefundAmount = 0);

    public record RevenuePointDto(DateTime PeriodStart, int BookingCount, decimal Revenue);
    public record RevenueTrendDto(List<RevenuePointDto> Points, decimal TotalRevenue);

    public record RoomPerformanceDto(long RoomId, string RoomName, int BookingCount, decimal TotalRevenue);
    public record OrganiserPerformanceDto(string OrganiserId, string OrganiserName, int BookingCount, decimal TotalSpent);
    public record CancellerDto(string OrganiserId, string OrganiserName, int CancelledCount);
    public record CancellationPointDto(DateTime PeriodStart, int CancelledCount);
    public record RoomCancellationDto(long RoomId, string RoomName, int CancelledCount);

    public record DashboardSummaryDto(
        BookingStatsDto Summary,
        RevenueTrendDto? RevenueTrend,
        List<RoomPerformanceDto>? TopRooms = null,
        List<OrganiserPerformanceDto>? TopOrganisers = null,
        List<CancellerDto>? TopCancellers = null,
        List<CancellationPointDto>? CancellationTrend = null,
        List<RoomCancellationDto>? RoomCancellations = null);
}