namespace MeetingRoomSystem.Modules.Booking.Entities
{
    public enum BookingPaymentStatus
    {
        NotRequired = 0,
        Paid = 1,
        Refunded = 2,
        Forfeited = 3,
        RefundPending = 4,
    }

    public enum PaymentState
    {
        Pending = 1,
        Paid = 2,
        Failed = 3,
        Refunded = 4,
        RefundFailed = 5,
    }
}
