namespace MeetingRoomSystem.Web.ViewModels.Profiles
{
    public class ProfileCalendarVM : ProfileTabVM
    {
        public int FullRefundHours { get; set; } = 24;
        public DateTime NowBaku { get; set; }
    }
}
