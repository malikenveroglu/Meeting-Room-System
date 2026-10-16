using MeetingRoomSystem.Web.Models;

namespace MeetingRoomSystem.Web.ViewModels.Coworking
{
    public class CoworkingSubscribeVM
    {
        public PublicRoomDto Room { get; set; } = null!;
        public int Months { get; set; } = 12;
        public string StartDate { get; set; } = string.Empty;
        public string MinDate { get; set; } = string.Empty;
        public string MaxDate { get; set; } = string.Empty;
        public string? Error { get; set; }
    }
}
