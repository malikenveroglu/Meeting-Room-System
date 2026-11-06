using MeetingRoomSystem.Modules.Booking.Services.Payments;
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
        Task PaymentRequestedAsync(BookingEntity booking);
        Task PaymentReceivedAsync(BookingEntity booking, decimal amount);
        Task PaymentExpiredAsync(BookingEntity booking);
        Task ChangeRequestedAsync(BookingEntity booking);
        Task ChangeTopUpRequestedAsync(BookingEntity booking);
        Task ChangeAppliedAsync(BookingEntity booking, BookingSnapshot previous, decimal paidAmount);
        Task ChangeClosedAsync(BookingEntity booking, string reason);
        Task ChangeWithdrawnAsync(BookingEntity booking);
        Task CustomerActionAsync(BookingEntity booking, string title, string details, BookingSnapshot? previous = null, bool recordHistory = false);
        Task PaymentRefundAsync(BookingEntity booking, PaymentRefundInfo refund);
        Task SubscriptionEndingAsync(BookingEntity booking, string renewPath);
        Task SubscriptionFrozenAsync(BookingEntity booking, bool byAdmin);
        Task SubscriptionUnfrozenAsync(BookingEntity booking, bool byAdmin);
        Task<bool> SubscriptionQrResendAsync(BookingEntity booking);
    }
}
