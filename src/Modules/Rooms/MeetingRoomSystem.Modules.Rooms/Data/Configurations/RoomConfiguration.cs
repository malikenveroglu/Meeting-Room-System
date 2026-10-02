using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MeetingRoomSystem.Modules.Rooms.Entities;

namespace MeetingRoomSystem.Modules.Rooms.Data.Configurations
{
    public class RoomConfiguration : IEntityTypeConfiguration<Room>
    {
        public void Configure(EntityTypeBuilder<Room> builder)
        {
            builder.ToTable("Rooms");
            builder.HasKey(r => r.Id);

            builder.Property(r => r.Name)
                .IsRequired()
                .HasMaxLength(150);

            builder.HasIndex(r => r.Name)
                .IsUnique();

            builder.Property(r => r.Capacity)
                .IsRequired();

            builder.Property(r => r.Tier)
                .IsRequired();

            builder.Property(r => r.PricePerHour)
                .IsRequired()
                .HasColumnType("decimal(10,2)");

            builder.Property(r => r.PricePerMonth)
                .IsRequired()
                .HasColumnType("decimal(10,2)");

            builder.Property(r => r.PhotoUrl)
                .HasMaxLength(300);

            builder.Property(r => r.CreatedAt)
                .IsRequired()
                .HasDefaultValueSql("GETUTCDATE()");

            builder.Property(r => r.IsDeleted)
                .HasDefaultValue(false);

            builder.HasOne(r => r.Floor)
                .WithMany(f => f.Rooms)
                .HasForeignKey(r => r.FloorId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasQueryFilter(r => !r.IsDeleted);
        }
    }
}