using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MeetingRoomSystem.Modules.Rooms.Entities;

namespace MeetingRoomSystem.Modules.Rooms.Data.Configurations
{
    public class DeletedFloorLogConfiguration : IEntityTypeConfiguration<DeletedFloorLog>
    {
        public void Configure(EntityTypeBuilder<DeletedFloorLog> builder)
        {
            builder.ToTable("DeletedFloorLogs");
            builder.HasKey(x => x.Id);

            builder.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(x => x.DeletedAt)
                .IsRequired()
                .HasDefaultValueSql("GETUTCDATE()");
        }
    }
}