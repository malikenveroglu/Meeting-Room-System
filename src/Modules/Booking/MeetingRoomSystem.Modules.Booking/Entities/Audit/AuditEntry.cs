namespace MeetingRoomSystem.Modules.Booking.Entities
{
    public class AuditEntry : BaseEntity
    {
        public DateTime At { get; set; } = DateTime.UtcNow;
        public string? ActorId { get; set; }
        public string? ActorName { get; set; }
        public string EntityType { get; set; } = string.Empty;
        public long EntityId { get; set; }
        public string? EntityKey { get; set; }
        public string EntityName { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
        public string? ChangesJson { get; set; }
    }
}
