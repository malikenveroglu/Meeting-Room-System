using BookingEntity = MeetingRoomSystem.Modules.Booking.Entities.Booking;

namespace MeetingRoomSystem.Modules.Booking.Services
{
    public record BookingSnapshot(
        string RoomName,
        DateTime StartTime,
        DateTime EndTime,
        string Title,
        IReadOnlyList<string> Participants,
        decimal TotalPrice,
        string? Code = null)
    {
        public static BookingSnapshot From(BookingEntity booking) => new(
            booking.RoomName,
            booking.StartTime,
            booking.EndTime,
            booking.Title,
            booking.Participants.ToList(),
            booking.TotalPrice,
            booking.Code);
    }
}
