using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MeetingRoomSystem.Modules.Rooms.Entities;

namespace MeetingRoomSystem.Modules.Rooms.Data.Configurations
{
    public class RoomPhotoConfiguration : IEntityTypeConfiguration<RoomPhoto>
    {
        public void Configure(EntityTypeBuilder<RoomPhoto> builder)
        {
            builder.HasKey(p => p.Id);

            builder.Property(p => p.PhotoUrl)
                .IsRequired()
                .HasMaxLength(300);

            builder.HasOne(p => p.Room)
                .WithMany(r => r.Photos)
                .HasForeignKey(p => p.RoomId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasQueryFilter(p => !p.Room.IsDeleted);
        }
    }
}