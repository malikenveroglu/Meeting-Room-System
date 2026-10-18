namespace MeetingRoomSystem.Modules.Booking.Entities
{
    public class Booking : BaseAccountableEntity
    {
        public long RoomId { get; set; }
        public string RoomName { get; set; } = string.Empty;
        public string OrganiserId { get; set; } = string.Empty;
        public string OrganiserName { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public List<string> Participants { get; set; } = new();
        public BookingType Type { get; set; } = BookingType.Hourly;
        public decimal TotalPrice { get; set; }
        public BookingStatus Status { get; set; } = BookingStatus.Confirmed;
        public string? RejectionReason { get; set; }
        public BookingPaymentStatus PaymentStatus { get; set; } = BookingPaymentStatus.NotRequired;
        public DateTime? PaymentDueAt { get; set; }
        public string? Note { get; set; }
        public DateTime? FrozenAt { get; set; }
        public int? FrozenRemainingDays { get; set; }
        public int FreezeCount { get; set; }
    }
}