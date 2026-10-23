using MeetingRoomSystem.Web.Utilities.Enums;

namespace MeetingRoomSystem.Web.Models
{
    public record RevenueDetailRowDto(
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

    public record RevenueDetailsDto(
        List<RevenueDetailRowDto> Items,
        decimal TotalAmount,
        int TotalCount,
        bool Truncated);
}
