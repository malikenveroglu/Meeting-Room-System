using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MeetingRoomSystem.Modules.Rooms.Entities;

namespace MeetingRoomSystem.Modules.Rooms.Data.Configurations
{
    public class DeletedRoomLogConfiguration : IEntityTypeConfiguration<DeletedRoomLog>
    {
        public void Configure(EntityTypeBuilder<DeletedRoomLog> builder)
        {
            builder.ToTable("DeletedRoomLogs");
            builder.HasKey(x => x.Id);

            builder.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(150);

            builder.Property(x => x.FloorName)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(x => x.EquipmentNamesJson)
                .IsRequired();

            builder.Property(x => x.DeletedAt)
                .IsRequired()
                .HasDefaultValueSql("GETUTCDATE()");

            // Qeyd: bu cədvələ qəsdən heç bir soft-delete query filter qoymuruq —
            // bu, "log" cədvəlidir, özü aktiv/silinmiş anlayışına tabe deyil.
        }
    }
}