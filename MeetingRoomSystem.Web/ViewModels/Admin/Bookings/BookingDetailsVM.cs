using MeetingRoomSystem.Web.Models;

namespace MeetingRoomSystem.Web.ViewModels.Admin.Bookings
{
    public class BookingDetailsVM
    {
        public BookingDto Booking { get; set; } = null!;
        public RoomDto? Room { get; set; }
        public UserDto? Organiser { get; set; }
        public string? Company { get; set; }
        public List<BookingHistoryDto> History { get; set; } = new();
    }
}