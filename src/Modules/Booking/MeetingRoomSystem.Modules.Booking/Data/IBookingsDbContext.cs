using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Entities;

namespace MeetingRoomSystem.Modules.Booking.Data
{
    public interface IBookingsDbContext
    {
        DbSet<Entities.Booking> Bookings { get; }

        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}