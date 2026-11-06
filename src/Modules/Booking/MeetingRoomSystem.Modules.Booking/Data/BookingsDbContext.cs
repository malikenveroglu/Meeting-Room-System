using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Entities;

namespace MeetingRoomSystem.Modules.Booking.Data
{
    public class BookingsDbContext : DbContext, IBookingsDbContext
    {
        public BookingsDbContext(DbContextOptions<BookingsDbContext> options) : base(options)
        {
        }

        public DbSet<Entities.Booking> Bookings { get; set; } = null!;
        public DbSet<RoomReview> RoomReviews { get; set; } = null!;
        public DbSet<Payment> Payments { get; set; } = null!;
        public DbSet<BookingHistory> BookingHistories { get; set; } = null!;
        public DbSet<Notification> Notifications { get; set; } = null!;
        public DbSet<Event> Events { get; set; } = null!;
        public DbSet<EventOrder> EventOrders { get; set; } = null!;
        public DbSet<EventTicket> EventTickets { get; set; } = null!;
        public DbSet<AuditEntry> AuditEntries { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.HasDefaultSchema(DbSchemas.Booking);
            builder.ApplyConfigurationsFromAssembly(typeof(BookingsDbContext).Assembly);
        }
    }
}
