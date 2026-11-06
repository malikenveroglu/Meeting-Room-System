using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MeetingRoomSystem.Modules.Booking.Entities;

namespace MeetingRoomSystem.Modules.Booking.Data.Configurations
{
    public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
    {
        public void Configure(EntityTypeBuilder<Payment> builder)
        {
            builder.ToTable("Payments");
            builder.HasKey(p => p.Id);

            builder.Property(p => p.UserId).IsRequired().HasMaxLength(450);
            builder.Property(p => p.Amount).IsRequired().HasColumnType("decimal(10,2)");
            builder.Property(p => p.RefundedAmount).HasColumnType("decimal(10,2)");
            builder.Property(p => p.Currency).IsRequired().HasMaxLength(3);
            builder.Property(p => p.Provider).IsRequired().HasMaxLength(50);
            builder.Property(p => p.ProviderReference).HasMaxLength(200);
            builder.Property(p => p.CheckoutUrl).HasMaxLength(1000);
            builder.Property(p => p.FailureReason).HasMaxLength(500);
            builder.Property(p => p.Status).IsRequired();

            builder.Property(p => p.CreatedAt)
                .IsRequired()
                .HasDefaultValueSql("GETUTCDATE()");

            builder.HasOne<Entities.Booking>()
                .WithMany()
                .HasForeignKey(p => p.BookingId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(p => p.BookingId);
            builder.HasIndex(p => p.UserId);
        }
    }
}
