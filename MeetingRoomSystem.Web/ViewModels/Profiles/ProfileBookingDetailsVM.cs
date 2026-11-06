using MeetingRoomSystem.Web.Models;

namespace MeetingRoomSystem.Web.ViewModels.Profiles
{
    public class ProfileBookingDetailsVM
    {
        public BookingDto Booking { get; set; } = null!;
        public PublicRoomDto? Room { get; set; }
        public DateTime NowBaku { get; set; }
    }
}
