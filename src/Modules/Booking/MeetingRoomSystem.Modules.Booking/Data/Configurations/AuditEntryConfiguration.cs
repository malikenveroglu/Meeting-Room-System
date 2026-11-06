using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MeetingRoomSystem.Modules.Booking.Entities;

namespace MeetingRoomSystem.Modules.Booking.Data.Configurations
{
    public class AuditEntryConfiguration : IEntityTypeConfiguration<AuditEntry>
    {
        public void Configure(EntityTypeBuilder<AuditEntry> builder)
        {
            builder.ToTable("AuditLog");
            builder.HasKey(a => a.Id);

            builder.Property(a => a.At).IsRequired();
            builder.Property(a => a.ActorId).HasMaxLength(450);
            builder.Property(a => a.ActorName).HasMaxLength(200);
            builder.Property(a => a.EntityType).IsRequired().HasMaxLength(50);
            builder.Property(a => a.EntityKey).HasMaxLength(450);
            builder.Property(a => a.EntityName).IsRequired().HasMaxLength(300);
            builder.Property(a => a.Action).IsRequired().HasMaxLength(50);
            builder.Property(a => a.ChangesJson);

            builder.HasIndex(a => a.At);
            builder.HasIndex(a => new { a.EntityType, a.EntityId, a.At });
        }
    }
}
