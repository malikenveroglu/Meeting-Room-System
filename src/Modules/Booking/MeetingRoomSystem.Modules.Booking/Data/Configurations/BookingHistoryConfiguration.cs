using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MeetingRoomSystem.Modules.Booking.Entities;

namespace MeetingRoomSystem.Modules.Booking.Data.Configurations
{
    public class BookingHistoryConfiguration : IEntityTypeConfiguration<BookingHistory>
    {
        public void Configure(EntityTypeBuilder<BookingHistory> builder)
        {
            builder.ToTable("BookingHistory");
            builder.HasKey(h => h.Id);

            builder.Property(h => h.At).IsRequired();
            builder.Property(h => h.ActorType).IsRequired();
            builder.Property(h => h.ActorId).HasMaxLength(450);
            builder.Property(h => h.ActorName).HasMaxLength(200);
            builder.Property(h => h.Action).IsRequired().HasMaxLength(200);
            builder.Property(h => h.Details).HasMaxLength(1500);

            builder.HasOne<Entities.Booking>()
                .WithMany()
                .HasForeignKey(h => h.BookingId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(h => new { h.BookingId, h.At });
        }
    }
}
