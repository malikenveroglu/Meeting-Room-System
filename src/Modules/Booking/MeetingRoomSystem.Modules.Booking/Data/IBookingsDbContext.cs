using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Entities;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace MeetingRoomSystem.Modules.Booking.Data
{
    public interface IBookingsDbContext
    {
        DbSet<Entities.Booking> Bookings { get; }
        DbSet<RoomReview> RoomReviews { get; }
        DbSet<Payment> Payments { get; }
        DbSet<BookingHistory> BookingHistories { get; }
        DbSet<Notification> Notifications { get; }
        DatabaseFacade Database { get; }

        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}