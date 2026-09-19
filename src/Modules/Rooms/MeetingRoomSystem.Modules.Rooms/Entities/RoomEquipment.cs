namespace MeetingRoomSystem.Modules.Rooms.Entities
{
    // Room <-> Equipment üçün many-to-many əlaqə cədvəli
    public class RoomEquipment : BaseEntity
    {
        public long RoomId { get; set; }
        public Room Room { get; set; } = null!;

        public long EquipmentId { get; set; }
        public Equipment Equipment { get; set; } = null!;
    }
}
