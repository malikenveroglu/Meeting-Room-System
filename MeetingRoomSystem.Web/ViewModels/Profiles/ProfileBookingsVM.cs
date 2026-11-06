using MeetingRoomSystem.Web.Models;
using MeetingRoomSystem.Web.Utilities.Enums;

namespace MeetingRoomSystem.Web.ViewModels.Profiles
{
    public class ProfileBookingsVM : ProfileTabVM
    {
        public PagedResultDto<BookingDto> Result { get; set; } = new(new List<BookingDto>(), 1, 10, 0);

        public BookingStatus? Status { get; set; }
        public DateTime? DateFrom { get; set; }
        public DateTime? DateTo { get; set; }
        public string? Search { get; set; }

        public BookingDto? AwaitingPayment { get; set; }
        public int AwaitingSeconds { get; set; }
        public bool AwaitingIsTopUp { get; set; }
        public decimal AwaitingAmount { get; set; }
        public int FullRefundHours { get; set; } = 24;
        public DateTime NowBaku { get; set; }

        public bool HasFilter => Status.HasValue || DateFrom.HasValue || DateTo.HasValue || !string.IsNullOrWhiteSpace(Search);
    }
}
