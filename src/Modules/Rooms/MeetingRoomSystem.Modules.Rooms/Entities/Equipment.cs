namespace MeetingRoomSystem.Modules.Rooms.Entities
{
    public class Equipment : BaseAccountableEntity
    {
        public string Name { get; set; } = string.Empty;

        public ICollection<RoomEquipment> RoomEquipments { get; set; } = new List<RoomEquipment>();
    }
}
