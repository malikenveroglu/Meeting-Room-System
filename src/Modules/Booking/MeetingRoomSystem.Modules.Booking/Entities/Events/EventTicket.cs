namespace MeetingRoomSystem.Modules.Booking.Entities
{
    public enum SeatCategory
    {
        Standard = 1,
        Premium = 2,
        Vip = 3,
    }

    public enum EventTicketStatus
    {
        Held = 1,
        Paid = 2,
        Cancelled = 3,
        Expired = 4,
    }

    public class EventTicket : BaseAccountableEntity
    {
        public long EventId { get; set; }
        public long OrderId { get; set; }
        public string SeatLabel { get; set; } = string.Empty;
        public int RowIndex { get; set; }
        public int SeatNumber { get; set; }
        public SeatCategory Category { get; set; }
        public decimal Price { get; set; }
        public string HolderName { get; set; } = string.Empty;
        public string? TicketNo { get; set; }
        public EventTicketStatus Status { get; set; } = EventTicketStatus.Held;
        public DateTime? CheckedInAt { get; set; }
        public string? CheckedInBy { get; set; }
    }
}
