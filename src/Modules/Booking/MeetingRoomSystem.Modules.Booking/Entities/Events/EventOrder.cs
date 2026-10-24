namespace MeetingRoomSystem.Modules.Booking.Entities
{
    public enum EventOrderStatus
    {
        Pending = 1,
        Paid = 2,
        Failed = 3,
        Expired = 4,
        Refunded = 5,
    }

    public class EventOrder : BaseAccountableEntity
    {
        public long EventId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string? UserEmail { get; set; }
        public EventOrderStatus Status { get; set; } = EventOrderStatus.Pending;
        public decimal Amount { get; set; }
        public string Currency { get; set; } = "AZN";
        public DateTime ExpiresAt { get; set; }
        public string Provider { get; set; } = string.Empty;
        public string? ProviderReference { get; set; }
        public DateTime? PaidAt { get; set; }
        public DateTime? RefundedAt { get; set; }
        public decimal? RefundedAmount { get; set; }
        public string? FailureReason { get; set; }
    }
}
