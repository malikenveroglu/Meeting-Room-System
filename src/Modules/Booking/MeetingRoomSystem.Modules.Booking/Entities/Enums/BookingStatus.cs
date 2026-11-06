namespace MeetingRoomSystem.Modules.Booking.Entities
{
    public enum BookingStatus
    {
        Confirmed = 1,
        Cancelled = 2,
        Pending = 3,
        Rejected = 4,
        AwaitingPayment = 5,
        PaymentExpired = 6,
    }
}