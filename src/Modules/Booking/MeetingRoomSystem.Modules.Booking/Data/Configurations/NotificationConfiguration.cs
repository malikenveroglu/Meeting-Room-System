using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MeetingRoomSystem.Modules.Booking.Entities;

namespace MeetingRoomSystem.Modules.Booking.Data.Configurations
{
    public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
    {
        public void Configure(EntityTypeBuilder<Notification> builder)
        {
            builder.ToTable("Notifications");
            builder.HasKey(n => n.Id);

            builder.Property(n => n.UserId).HasMaxLength(450);
            builder.Property(n => n.Title).IsRequired().HasMaxLength(200);
            builder.Property(n => n.Body).HasMaxLength(1000);
            builder.Property(n => n.Url).HasMaxLength(500);
            builder.Property(n => n.DedupeKey).HasMaxLength(100);

            builder.Property(n => n.CreatedAt)
                .IsRequired()
                .HasDefaultValueSql("GETUTCDATE()");

            builder.HasIndex(n => new { n.UserId, n.IsRead });
            builder.HasIndex(n => new { n.ForAdmin, n.IsRead });
            builder.HasIndex(n => n.DedupeKey)
                .IsUnique()
                .HasFilter("[DedupeKey] IS NOT NULL");
        }
    }
}
