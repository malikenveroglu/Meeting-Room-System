using MeetingRoomSystem.Web.Models;
using MeetingRoomSystem.Web.Utilities.Enums;

namespace MeetingRoomSystem.Web.ViewModels.Profiles
{
    public class ProfilePaymentsVM : ProfileTabVM
    {
        public MyPaymentsDto Result { get; set; } = new(new List<PaymentListItemDto>(), 1, 10, 0, 0, 0);

        public PaymentState? Status { get; set; }
        public DateTime? DateFrom { get; set; }
        public DateTime? DateTo { get; set; }

        public bool HasFilter => Status.HasValue || DateFrom.HasValue || DateTo.HasValue;
    }
}
