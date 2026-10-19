using MeetingRoomSystem.Web.Models;

namespace MeetingRoomSystem.Web.ViewModels.Bookings
{
    public class BookingChangeVM
    {
        public BookingDto Booking { get; set; } = null!;
        public bool Monthly { get; set; }

        public bool Locked { get; set; }

        public bool PaidChange { get; set; }

        public int FullRefundHours { get; set; }
        public bool Refundable { get; set; }

        public string? Title { get; set; }
        public string? ParticipantsRaw { get; set; }
        public DateTime? Date { get; set; }
        public DateTime? EndDate { get; set; }
        public TimeSpan? From { get; set; }
        public TimeSpan? To { get; set; }
        public long RoomId { get; set; }

        public string? Error { get; set; }
    }
}
