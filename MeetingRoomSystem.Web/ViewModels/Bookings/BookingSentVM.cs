using MeetingRoomSystem.Web.Models;

namespace MeetingRoomSystem.Web.ViewModels.Bookings
{
    public class BookingSentVM
    {
        public BookingDto Booking { get; set; } = null!;
        public int? Capacity { get; set; }
        public int PaymentSecondsLeft { get; set; }
        public string? QrToken { get; set; }
    }
}
