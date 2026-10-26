namespace MeetingRoomSystem.Modules.Booking.Entities
{
    public class Payment : BaseAccountableEntity
    {
        public long BookingId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string Currency { get; set; } = "AZN";
        public string Provider { get; set; } = string.Empty;
        public string? ProviderReference { get; set; }
        public string? CheckoutUrl { get; set; }
        public PaymentState Status { get; set; } = PaymentState.Pending;
        public DateTime? PaidAt { get; set; }
        public DateTime? RefundedAt { get; set; }
        public decimal? RefundedAmount { get; set; }
        public string? FailureReason { get; set; }
    }
}
