using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MeetingRoomSystem.Modules.Booking.Entities;

namespace MeetingRoomSystem.Modules.Booking.Data.Configurations
{
    public class RoomReviewConfiguration : IEntityTypeConfiguration<RoomReview>
    {
        public void Configure(EntityTypeBuilder<RoomReview> builder)
        {
            builder.ToTable("RoomReviews");
            builder.HasKey(r => r.Id);

            builder.Property(r => r.RoomName).IsRequired().HasMaxLength(150);
            builder.Property(r => r.ReviewerId).IsRequired().HasMaxLength(450);
            builder.Property(r => r.ReviewerName).IsRequired().HasMaxLength(100);
            builder.Property(r => r.Rating).IsRequired();
            builder.Property(r => r.Comment).HasMaxLength(500);
            builder.Property(r => r.IsHidden).IsRequired().HasDefaultValue(false);

            builder.Property(r => r.CreatedAt)
                .IsRequired()
                .HasDefaultValueSql("GETUTCDATE()");

            builder.HasIndex(r => r.BookingId).IsUnique();
            builder.HasIndex(r => new { r.RoomId, r.IsHidden });
        }
    }
}
