using MeetingRoomSystem.Web.Models;
using MeetingRoomSystem.Web.Utilities.Enums;

namespace MeetingRoomSystem.Web.ViewModels.Bookings
{
    public class BookingFormVM
    {
        public long RoomId { get; set; }

        public DateTime? Date { get; set; }
        public DateTime? EndDate { get; set; }
        public TimeSpan? From { get; set; }
        public TimeSpan? To { get; set; }
        public string? Title { get; set; }
        public string? Note { get; set; }
        public string? ParticipantsRaw { get; set; }
        public PublicRoomDto? Room { get; set; }
        public decimal PricePerHour { get; set; }
        public decimal PricePerMonth { get; set; }
        public bool PriceKnown { get; set; }
        public BookingType Kind { get; set; }
        public decimal? Estimate { get; set; }
        public string? DurationText { get; set; }
    }
}
