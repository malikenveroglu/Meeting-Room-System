namespace MeetingRoomSystem.Modules.Rooms.Entities
{
    public class Room : BaseAccountableEntity
    {
        public string Name { get; set; } = string.Empty;
        public int Capacity { get; set; }

        public long FloorId { get; set; }
        public Floor Floor { get; set; } = null!;

        public ICollection<RoomEquipment> RoomEquipments { get; set; } = new List<RoomEquipment>();
    }
}
