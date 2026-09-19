namespace MeetingRoomSystem.Modules.Rooms.Entities
{
    // F8: admin idarə edir — mərtəbələr (məsələn "1-ci mərtəbə", "2-ci mərtəbə")
    public class Floor : BaseAccountableEntity
    {
        public string Name { get; set; } = string.Empty;

        public ICollection<Room> Rooms { get; set; } = new List<Room>();
    }
}
