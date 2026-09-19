using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Rooms.Entities;

namespace MeetingRoomSystem.Modules.Rooms.Data
{
    // Handler-lər birbaşa RoomsDbContext-dən yox, bu interfeysdən asılıdır (test/mock üçün)
    public interface IRoomsDbContext
    {
        DbSet<Room> Rooms { get; }
        DbSet<Floor> Floors { get; }
        DbSet<Equipment> Equipment { get; }
        DbSet<RoomEquipment> RoomEquipments { get; }

        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}
