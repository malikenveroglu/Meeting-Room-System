using MeetingRoomSystem.Web.Models;

namespace MeetingRoomSystem.Web.ViewModels.Payments
{
    public class PaymentCheckoutVM
    {
        public BookingDto Booking { get; set; } = null!;
        public PaymentStartDto Payment { get; set; } = null!;
        public int SecondsLeft { get; set; }
        public bool TopUp { get; set; }
    }
}
