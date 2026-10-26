namespace MeetingRoomSystem.Modules.Booking.Entities
{
    public class BookingHistory : BaseEntity
    {
        public long BookingId { get; set; }
        public DateTime At { get; set; } = DateTime.UtcNow;
        public BookingActorType ActorType { get; set; }
        public string? ActorId { get; set; }
        public string? ActorName { get; set; }
        public string Action { get; set; } = string.Empty;
        public string? Details { get; set; }
    }
}
