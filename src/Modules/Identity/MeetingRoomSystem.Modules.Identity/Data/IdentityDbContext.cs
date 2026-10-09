using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Identity.Entities;
using Microsoft.AspNetCore.Identity;

namespace MeetingRoomSystem.Modules.Identity.Data
{
    public class IdentityDbContext : IdentityDbContext<AppUser>, IIdentityDbContext
    {
        public IdentityDbContext(DbContextOptions<IdentityDbContext> options) : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<AppUser>(b =>
            {
                b.ToTable("Users");
                b.Property(u => u.Company).HasMaxLength(100);
            });
            builder.Entity<IdentityRole>(b => b.ToTable("Roles"));
            builder.HasDefaultSchema(DbSchemas.Identity);
        }
    }
}
