using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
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

            builder.Property(b => b.RejectionReason).HasMaxLength(500);

            builder.Property(b => b.Note).HasMaxLength(500);

            builder.Property(b => b.Code).HasMaxLength(16);

            builder.Property(b => b.PaymentStatus).IsRequired();

            builder.Property(b => b.Type).IsRequired();

            builder.Property(b => b.TotalPrice)
                .IsRequired()
                .HasColumnType("decimal(10,2)");

            builder.Property(b => b.ChangeRoomName).HasMaxLength(150);

            builder.Property(b => b.ChangePrice).HasColumnType("decimal(10,2)");

            builder.Property(b => b.OriginalTotalPrice).HasColumnType("decimal(10,2)");

            builder.Property(b => b.Participants)
                .HasConversion(
                    v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                    v => JsonSerializer.Deserialize<List<string>>(v, (JsonSerializerOptions?)null) ?? new List<string>())
                .Metadata.SetValueComparer(new ValueComparer<List<string>>(
                    (a, b) => (a ?? new()).SequenceEqual(b ?? new()),
                    v => v.Aggregate(0, (hash, s) => HashCode.Combine(hash, s.GetHashCode())),
                    v => v.ToList()));

            builder.Property(b => b.CreatedAt)
                .IsRequired()
                .HasDefaultValueSql("GETUTCDATE()");

            builder.HasIndex(b => new { b.RoomId, b.StartTime, b.EndTime });

            builder.HasIndex(b => b.OrganiserId);

            builder.HasIndex(b => b.Code).IsUnique().HasFilter("[Code] IS NOT NULL");

            builder.HasIndex(b => b.CodeNumber).IsUnique().HasFilter("[CodeNumber] IS NOT NULL");
        }
    }
}