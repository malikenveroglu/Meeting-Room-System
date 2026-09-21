namespace MeetingRoomSystem.Modules.Rooms.Entities
{
    public class Floor : BaseAccountableEntity
    {
        public string Name { get; set; } = string.Empty;

        public ICollection<Room> Rooms { get; set; } = new List<Room>();
    }
}
