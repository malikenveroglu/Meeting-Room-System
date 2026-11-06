using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Rooms.Entities;

namespace MeetingRoomSystem.Modules.Rooms.Data
{
    public interface IRoomsDbContext
    {
        DbSet<Room> Rooms { get; }
        DbSet<Floor> Floors { get; }
        DbSet<Equipment> Equipment { get; }
        DbSet<RoomEquipment> RoomEquipments { get; }
        DbSet<DeletedRoomLog> DeletedRoomLogs { get; }
        DbSet<DeletedFloorLog> DeletedFloorLogs { get; }
        DbSet<DeletedEquipmentLog> DeletedEquipmentLogs { get; }
        DbSet<RoomPhoto> RoomPhotos { get; }

        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}
