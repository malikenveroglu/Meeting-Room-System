using MeetingRoomSystem.Web.Utilities.Enums;

namespace MeetingRoomSystem.Web.Models
{
    public record PaymentListItemDto(
        long Id,
        long BookingId,
        string BookingTitle,
        string RoomName,
        DateTime BookingStartTime,
        DateTime BookingEndTime,
        decimal Amount,
        string Currency,
        PaymentState Status,
        DateTime CreatedAt,
        DateTime? PaidAt,
        DateTime? RefundedAt,
        decimal? RefundedAmount);

    public record MyPaymentsDto(
        List<PaymentListItemDto> Items,
        int Page,
        int PageSize,
        int TotalCount,
        decimal TotalPaid,
        decimal TotalRefunded)
    {
        public int TotalPages => TotalCount == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
    }
}
