namespace MeetingRoomSystem.Modules.Rooms.Entities
{
    public class Equipment : BaseAccountableEntity
    {
        public string Name { get; set; } = string.Empty;
        public string? PhotoUrl { get; set; }
        public int DefaultRoomTypes { get; set; }
        public int DefaultTiers { get; set; }

        public ICollection<RoomEquipment> RoomEquipments { get; set; } = new List<RoomEquipment>();
    }
}
