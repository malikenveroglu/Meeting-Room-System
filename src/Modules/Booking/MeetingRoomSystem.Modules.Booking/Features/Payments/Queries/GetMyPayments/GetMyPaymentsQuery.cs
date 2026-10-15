using MediatR;
using MeetingRoomSystem.Modules.Booking.Entities;

namespace MeetingRoomSystem.Modules.Booking.Features.Payments.Queries.GetMyPayments
{
    public record GetMyPaymentsQuery(
        string UserId,
        PaymentState? Status = null,
        DateTime? DateFrom = null,
        DateTime? DateTo = null,
        int Page = 1,
        int PageSize = 10) : IRequest<MyPaymentsResponse>;

    public record PaymentListItem(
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

    public record MyPaymentsResponse(
        List<PaymentListItem> Items,
        int Page,
        int PageSize,
        int TotalCount,
        decimal TotalPaid,
        decimal TotalRefunded)
    {
        public int TotalPages => TotalCount == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
    }
}
