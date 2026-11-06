using BookingEntity = MeetingRoomSystem.Modules.Booking.Entities.Booking;

namespace MeetingRoomSystem.Modules.Booking.Services
{
    public interface IBookingAudit
    {
        Task RecordAsync(BookingEntity booking, string action, string? details = null);
    }
}
