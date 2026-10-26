namespace MeetingRoomSystem.Modules.Rooms.Entities
{
    public class DeletedFloorLog
    {
        public long Id { get; set; }

        public long OriginalFloorId { get; set; }
        public string Name { get; set; } = string.Empty;

        public DateTime DeletedAt { get; set; }
    }
}