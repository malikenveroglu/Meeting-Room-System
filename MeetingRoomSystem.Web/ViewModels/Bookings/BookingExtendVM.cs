using MeetingRoomSystem.Web.Models;

namespace MeetingRoomSystem.Web.ViewModels.Bookings
{
    public class BookingExtendVM
    {
        public BookingDto Booking { get; set; } = null!;
        public PublicRoomDto Room { get; set; } = null!;
        public bool Monthly { get; set; }

        public decimal PricePerHour { get; set; }
        public decimal PricePerMonth { get; set; }
        public bool PriceKnown { get; set; }

        public DateTime? EndDate { get; set; }
        public TimeSpan? To { get; set; }

        public decimal? Estimate { get; set; }
        public string? DurationText { get; set; }
        public string? Error { get; set; }
    }
}
