namespace MeetingRoomSystem.Modules.Rooms.Entities
{
    // F8: admin idarə edir — avadanlıq növləri (Proyektor, Video-konfrans, Ağ lövhə və s.)
    public class Equipment : BaseAccountableEntity
    {
        public string Name { get; set; } = string.Empty;

        public ICollection<RoomEquipment> RoomEquipments { get; set; } = new List<RoomEquipment>();
    }
}
