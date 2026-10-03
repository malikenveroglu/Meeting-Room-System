using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Rooms.Entities;

namespace MeetingRoomSystem.Modules.Rooms.Data
{
    public class RoomsDbContext : DbContext, IRoomsDbContext
    {
        public RoomsDbContext(DbContextOptions<RoomsDbContext> options) : base(options)
        {
        }

        public DbSet<Room> Rooms { get; set; } = null!;
        public DbSet<Floor> Floors { get; set; } = null!;
        public DbSet<Equipment> Equipment { get; set; } = null!;
        public DbSet<RoomEquipment> RoomEquipments { get; set; } = null!;
        public DbSet<DeletedRoomLog> DeletedRoomLogs { get; set; } = null!;
        public DbSet<DeletedFloorLog> DeletedFloorLogs { get; set; } = null!;
        public DbSet<DeletedEquipmentLog> DeletedEquipmentLogs { get; set; } = null!;
        public DbSet<RoomPhoto> RoomPhotos { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.HasDefaultSchema(DbSchemas.Rooms);
            builder.ApplyConfigurationsFromAssembly(typeof(RoomsDbContext).Assembly);
        }
    }
}
