using MeetingRoomSystem.Web.Models;

namespace MeetingRoomSystem.Web.ViewModels.Profiles
{
    public class ProfileSubscriptionsVM : ProfileTabVM
    {
        public List<SubscriptionItemVM> Items { get; set; } = new();
        public BookingDto? AwaitingPayment { get; set; }
        public int AwaitingSeconds { get; set; }
        public bool AwaitingIsTopUp { get; set; }
        public decimal AwaitingAmount { get; set; }
        public int FullRefundHours { get; set; } = 24;
        public DateTime NowBaku { get; set; }
    }

    public record SubscriptionUpgradeOption(int Months, string Title, decimal Price, decimal Difference);

    public class SubscriptionItemVM
    {
        public BookingDto Booking { get; set; } = null!;
        public string? QrToken { get; set; }
        public string State { get; set; } = "closed";
        public int Months { get; set; }
        public bool CanRenew { get; set; }
        public bool CanFreeze { get; set; }
        public List<SubscriptionUpgradeOption> UpgradeOptions { get; set; } = new();
        public DateTime RenewStart { get; set; }
    }
}
