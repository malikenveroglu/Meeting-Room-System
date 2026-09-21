using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MeetingRoomSystem.Modules.Booking.Entities;

namespace MeetingRoomSystem.Modules.Booking.Data.Configurations
{
    public class BookingConfiguration : IEntityTypeConfiguration<Entities.Booking>
    {
        public void Configure(EntityTypeBuilder<Entities.Booking> builder)
        {
            builder.ToTable("Bookings");
            builder.HasKey(b => b.Id);

            builder.Property(b => b.Title)
                .IsRequired()
                .HasMaxLength(200);

            builder.Property(b => b.RoomName)
                .IsRequired()
                .HasMaxLength(150);

            builder.Property(b => b.OrganiserId)
                .IsRequired()
                .HasMaxLength(450);

            builder.Property(b => b.OrganiserName)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(b => b.StartTime).IsRequired();
            builder.Property(b => b.EndTime).IsRequired();
            builder.Property(b => b.Status).IsRequired();

            builder.Property(b => b.CreatedAt)
                .IsRequired()
                .HasDefaultValueSql("GETUTCDATE()");

            
            builder.HasIndex(b => new { b.RoomId, b.StartTime, b.EndTime });

            builder.HasIndex(b => b.OrganiserId);
        }
    }
}