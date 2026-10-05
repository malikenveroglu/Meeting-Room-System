namespace MeetingRoomSystem.Modules.Rooms.Entities
{
    public class RoomPhoto
    {
        public long Id { get; set; }

        public long RoomId { get; set; }
        public Room Room { get; set; } = null!;
        public string PhotoUrl { get; set; } = string.Empty;
        public bool IsMain { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}