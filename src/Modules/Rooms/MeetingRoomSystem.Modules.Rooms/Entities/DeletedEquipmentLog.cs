namespace MeetingRoomSystem.Modules.Rooms.Entities
{
    public class DeletedEquipmentLog
    {
        public long Id { get; set; }

        public long OriginalEquipmentId { get; set; }
        public string Name { get; set; } = string.Empty;

        public DateTime DeletedAt { get; set; }
    }
}