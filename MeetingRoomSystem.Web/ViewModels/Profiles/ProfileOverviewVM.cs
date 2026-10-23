using MeetingRoomSystem.Web.Models;

namespace MeetingRoomSystem.Web.ViewModels.Profiles
{
    public class ProfileOverviewVM : ProfileTabVM
    {
        public List<BookingDto> Upcoming { get; set; } = new();
        public BookingDto? NextBooking { get; set; }
        public List<BookingDto> Ongoing { get; set; } = new();
        public BookingDto? AwaitingPayment { get; set; }
        public int AwaitingSeconds { get; set; }
        public bool AwaitingIsTopUp { get; set; }
        public decimal AwaitingAmount { get; set; }
        public int UpcomingCount { get; set; }
        public int AwaitingCount { get; set; }
        public decimal PaidThisMonth { get; set; }
        public int PaidThisMonthCount { get; set; }
        public List<PaymentListItemDto> RecentPayments { get; set; } = new();
        public int FullRefundHours { get; set; } = 24;
        public DateTime NowBaku { get; set; }
    }
}
