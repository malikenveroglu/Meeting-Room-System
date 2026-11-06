using MeetingRoomSystem.Web.Models;

namespace MeetingRoomSystem.Web.ViewModels.Profiles
{
    public class ProfileNotificationsVM : ProfileTabVM
    {
        public NotificationPageDto Result { get; set; } = new(new List<NotificationDto>(), 1, 15, 0, 0);
        public bool UnreadOnly { get; set; }
    }
}
