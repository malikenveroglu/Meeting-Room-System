using MeetingRoomSystem.Web.Models;

namespace MeetingRoomSystem.Web.ViewModels.Admin.Coworking
{
    public class CoworkingIndexVM
    {
        public RoomDto? Space { get; set; }

        public List<CoworkingRowVM> Rows { get; set; } = new();
        public string Filter { get; set; } = "all";
        public int? Plan { get; set; }
        public DateTime? DateFrom { get; set; }
        public DateTime? DateTo { get; set; }
        public string? Q { get; set; }
        public int TotalCount { get; set; }
        public int ActiveCount { get; set; }
        public int ExpiringCount { get; set; }
        public int UpcomingCount { get; set; }
        public int FrozenCount { get; set; }
        public int PendingCount { get; set; }
        public int AwaitingPaymentCount { get; set; }
        public int EndedCount { get; set; }
        public int ClosedCount { get; set; }
        public int CancelledCount { get; set; }
        public int RejectedCount { get; set; }
        public int PaymentExpiredCount { get; set; }
        public List<CoworkingFilterVM> Filters { get; set; } = new();
        public int OccupiedToday { get; set; }
        public List<OccupancyPointVM> Forecast { get; set; } = new();
        public CoworkingStatsVM Stats { get; set; } = new();
        public bool HasExtraFilters => Plan.HasValue || DateFrom.HasValue || DateTo.HasValue || !string.IsNullOrWhiteSpace(Q);
    }

    public record CoworkingFilterVM(string Key, string Text, int Count);

    public record OccupancyPointVM(string Label, int Occupied);

    public class CoworkingRowVM
    {
        public BookingDto Booking { get; set; } = null!;
        public string State { get; set; } = "closed";
        public int Months { get; set; }
        public bool CanApprove { get; set; }
        public bool SpaceFullForApprove { get; set; }
        public bool CanFreeze { get; set; }
        public bool CanUnfreeze { get; set; }
        public bool CanRenew { get; set; }
        public bool CanCancel { get; set; }
        public bool HasQr { get; set; }
        public DateTime RenewStart { get; set; }
        public int DaysLeft { get; set; }
    }

    public class CoworkingStatsVM
    {
        public List<MonthStatVM> Months { get; set; } = new();
        public List<PlanStatVM> Plans { get; set; } = new();
        public int RenewalEligible { get; set; }
        public int RenewalRenewed { get; set; }
        public decimal TotalRevenue { get; set; }

        public int RenewalRatePercent =>
            RenewalEligible == 0 ? 0 : (int)Math.Round(RenewalRenewed * 100.0 / RenewalEligible);
    }

    public record MonthStatVM(string Label, int NewCount, decimal Revenue);

    public record PlanStatVM(int Months, string Label, int Count, decimal Revenue);
}
