namespace MeetingRoomSystem.Modules.Booking.Entities
{
    public enum EventStatus
    {
        Draft = 1,
        Published = 2,
        Cancelled = 3,
    }

    public class Event : BaseAccountableEntity
    {
        public string Code { get; set; } = string.Empty;
        public int CodeNumber { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Category { get; set; } = "Brifinq";
        public string? Description { get; set; }
        public string? ProgramText { get; set; }
        public string SpeakerName { get; set; } = string.Empty;
        public string? SpeakerTitle { get; set; }
        public string? SpeakerBio { get; set; }
        public string OrganizerName { get; set; } = string.Empty;
        public string? OrganizerContact { get; set; }
        public string? ImageUrl { get; set; }
        public long RoomId { get; set; }
        public string HallName { get; set; } = string.Empty;
        public long? HallBookingId { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public int Capacity { get; set; }
        public string LayoutKey { get; set; } = SeatLayout.DefaultLayoutKey;
        public string RowCategories { get; set; } = string.Empty;
        public decimal VipPrice { get; set; }
        public decimal PremiumPrice { get; set; }
        public decimal StandardPrice { get; set; }
        public int OrganizerSharePercent { get; set; } = 50;
        public EventStatus Status { get; set; } = EventStatus.Draft;
        public string? CancelReason { get; set; }
        public DateTime? CancelledAt { get; set; }
        public string CreatedByAdminId { get; set; } = string.Empty;
    }
}
