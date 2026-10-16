using MeetingRoomSystem.Web.Models;

namespace MeetingRoomSystem.Web.ViewModels.Admin.Coworking
{
    public class CoworkingIndexVM
    {
        public RoomDto? Space { get; set; }

        public List<BookingDto> Subscriptions { get; set; } = new();
        public string Filter { get; set; } = "all";
        public int ActiveCount { get; set; }
        public int UpcomingCount { get; set; }
        public int PendingCount { get; set; }
        public int AwaitingPaymentCount { get; set; }
        public int TotalCount { get; set; }

        public List<CoworkingFilterVM> Filters { get; set; } = new();
    }

    public record CoworkingFilterVM(string Key, string Text, int Count);
}
