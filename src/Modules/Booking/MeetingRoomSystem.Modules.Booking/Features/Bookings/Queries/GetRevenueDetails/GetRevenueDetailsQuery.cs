using MediatR;
using MeetingRoomSystem.Modules.Booking.Entities;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetRevenueDetails
{
    public enum RevenueDetailKind
    {
        Revenue = 1,
        Confirmed = 2,
        Forfeited = 3,
        Refunded = 4,
        RefundPending = 5,
        Awaiting = 6,
        ChangeRefund = 7,
    }

    public record GetRevenueDetailsQuery(
        RevenueDetailKind Kind,
        DateTime? From = null,
        DateTime? To = null) : IRequest<RevenueDetailsResponse>;

    public record RevenueDetailRow(
        long BookingId,
        string OrganiserName,
        string Title,
        string RoomName,
        BookingType Type,
        DateTime StartTime,
        DateTime EndTime,
        BookingStatus Status,
        BookingPaymentStatus PaymentStatus,
        decimal TotalPrice,
        decimal Amount,
        DateTime? EventAt,
        string? Info,
        string? Code = null);

    public record RevenueDetailsResponse(
        RevenueDetailKind Kind,
        List<RevenueDetailRow> Items,
        decimal TotalAmount,
        int TotalCount,
        bool Truncated);
}
