using BookingEntity = MeetingRoomSystem.Modules.Booking.Entities.Booking;

namespace MeetingRoomSystem.Modules.Booking.Services
{
    public interface IBookingNotifier
    {
        Task RequestCreatedAsync(BookingEntity booking);
        Task CreatedByAdminAsync(BookingEntity booking);
        Task ApprovedAsync(BookingEntity booking);
        Task RejectedAsync(BookingEntity booking);
        Task CancelledAsync(BookingEntity booking, bool cancelledByAdmin);
        Task UpdatedAsync(BookingEntity booking, BookingSnapshot previous, bool editedByAdmin, bool awaitingApproval, bool notifyAdmin);
        Task BulkCancelledAsync(string organiserId, IReadOnlyList<BookingEntity> bookings, string reason);
    }
}
