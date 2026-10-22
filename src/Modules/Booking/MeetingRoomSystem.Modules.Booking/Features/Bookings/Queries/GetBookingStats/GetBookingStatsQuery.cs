using MediatR;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetBookingStats
{
    public record GetBookingStatsQuery(
    DateTime? From = null,
    DateTime? To = null) : IRequest<BookingStatsResponse>;

    public record BookingStatsResponse(
        int TotalBookings,
        int ConfirmedCount,
        int CancelledCount,
        double CancellationRatePercent,
        int TodayBookingsCount,
        int UpcomingBookingsCount,
        int TotalParticipants,
        decimal TotalRevenue,
        decimal AverageBookingPrice,
        RoomStat? MostBookedRoom,
        FloorStat? BusiestFloor,
        OrganiserStat? TopOrganiser,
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

    public record RoomStat(string RoomName, int BookingCount);
    public record FloorStat(string FloorName, int BookingCount);
    public record OrganiserStat(string OrganiserName, int BookingCount);
}