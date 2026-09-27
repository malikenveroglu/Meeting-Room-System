namespace MeetingRoomSystem.Modules.Booking.Entities
{
    public abstract class BaseAccountableEntity : BaseEntity
    {
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

        protected BaseAccountableEntity()
        {
            CreatedAt = DateTime.UtcNow;
        }
    }
}