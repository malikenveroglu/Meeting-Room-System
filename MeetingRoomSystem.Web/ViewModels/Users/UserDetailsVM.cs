using MeetingRoomSystem.Web.Models;
using MeetingRoomSystem.Web.Utilities.Enums;

namespace MeetingRoomSystem.Web.ViewModels.Admin.Users
{
    public class UserDetailsVM
    {
        public UserDto User { get; set; } = null!;
        public CustomerStatsDto Stats { get; set; } = null!;
        public List<BookingDto> Upcoming { get; set; } = new();
        public PagedResultDto<BookingDto> History { get; set; } = null!;
        public BookingStatus? StatusFilter { get; set; }
        public DateTime NowBaku { get; set; }
    }
}