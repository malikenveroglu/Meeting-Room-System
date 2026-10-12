namespace MeetingRoomSystem.Modules.Booking.Entities
{
    public class RoomReview : BaseAccountableEntity
    {
        public long BookingId { get; set; }
        public long RoomId { get; set; }
        public string RoomName { get; set; } = string.Empty;
        public string ReviewerId { get; set; } = string.Empty;
        public string ReviewerName { get; set; } = string.Empty;
        public int Rating { get; set; }
        public string? Comment { get; set; }
        public bool IsHidden { get; set; }
    }
}
