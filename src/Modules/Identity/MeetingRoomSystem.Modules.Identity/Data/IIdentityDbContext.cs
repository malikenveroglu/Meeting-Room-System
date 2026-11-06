using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Identity.Entities;

namespace MeetingRoomSystem.Modules.Identity.Data
{
    public interface IIdentityDbContext
    {
        DbSet<AppUser> Users { get; }
        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

        DbSet<PendingRegistration> PendingRegistrations { get; }
    }
}