namespace MeetingRoomSystem.Modules.Booking.Entities
{
    public class Notification : BaseAccountableEntity
    {
        public string? UserId { get; set; }
        public bool ForAdmin { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Body { get; set; }
        public string? Url { get; set; }
        public bool IsRead { get; set; }
        public DateTime? ReadAt { get; set; }
        public string? DedupeKey { get; set; }
    }
}
