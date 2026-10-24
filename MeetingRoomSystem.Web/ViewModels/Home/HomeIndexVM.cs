using MeetingRoomSystem.Web.Models;

namespace MeetingRoomSystem.Web.ViewModels.Home
{
    public record TopRoomVM(PublicRoomDto Room, RoomRatingDto Rating);

    public class HomeIndexVM
    {
        public List<TopRoomVM> TopRooms { get; set; } = new();
        public List<EventCardDto> Events { get; set; } = new();
    }
}
