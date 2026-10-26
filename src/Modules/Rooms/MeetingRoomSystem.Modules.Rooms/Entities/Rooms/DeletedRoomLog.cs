namespace MeetingRoomSystem.Modules.Rooms.Entities
{
    public class DeletedRoomLog
    {
        public long Id { get; set; }

        public long OriginalRoomId { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Capacity { get; set; }
        public long FloorId { get; set; }
        public string FloorName { get; set; } = string.Empty;
        public string EquipmentNamesJson { get; set; } = "[]";
        public DateTime DeletedAt { get; set; }
    }
}