using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking;

namespace MeetingRoomSystem.Modules.Booking.Services
{
    public interface IBookingChangeService
    {
        Task<BookingResponse> ApproveAsync(long bookingId, CancellationToken cancellationToken);

        Task<BookingResponse> RejectAsync(long bookingId, string reason, CancellationToken cancellationToken);

        Task<BookingResponse> WithdrawAsync(long bookingId, string userId, bool isAdmin, CancellationToken cancellationToken);
    }
}
