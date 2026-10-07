namespace MeetingRoomSystem.Modules.Rooms.Entities
{
    public class Room : BaseAccountableEntity
    {
        public string Name { get; set; } = string.Empty;
        public int Capacity { get; set; }

        public long FloorId { get; set; }
        public Floor Floor { get; set; } = null!;   
        public RoomTier Tier { get; set; } = RoomTier.Standard;
        public RoomType Type { get; set; } = RoomType.MeetingRoom;
        public decimal PricePerHour { get; set; }
        public decimal PricePerMonth { get; set; }
        public ICollection<RoomPhoto> Photos { get; set; } = new List<RoomPhoto>();

        public ICollection<RoomEquipment> RoomEquipments { get; set; } = new List<RoomEquipment>();
    }
}