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

        public DbSet<PendingRegistration> PendingRegistrations { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<AppUser>(b =>
            {
                b.ToTable("Users");
                b.Property(u => u.Company).HasMaxLength(100);
                b.Property(u => u.AvatarUrl).HasMaxLength(300);
            });
            builder.Entity<IdentityRole>(b => b.ToTable("Roles"));
            builder.Entity<PendingRegistration>(b =>
            {
                b.ToTable("PendingRegistrations");
                b.HasKey(p => p.Id);
                b.Property(p => p.Email).HasMaxLength(256).IsRequired();
                b.Property(p => p.NormalizedEmail).HasMaxLength(256).IsRequired();
                b.Property(p => p.Username).HasMaxLength(256).IsRequired();
                b.Property(p => p.NormalizedUsername).HasMaxLength(256).IsRequired();
                b.Property(p => p.Name).HasMaxLength(100).IsRequired();
                b.Property(p => p.Surname).HasMaxLength(100).IsRequired();
                b.Property(p => p.Company).HasMaxLength(100);
                b.Property(p => p.PasswordHash).IsRequired();
                b.Property(p => p.TokenHash).HasMaxLength(64).IsRequired();
                b.HasIndex(p => p.NormalizedEmail).IsUnique();
                b.HasIndex(p => p.TokenHash).IsUnique();
                b.HasIndex(p => p.ExpiresAt);
            });
            builder.HasDefaultSchema(DbSchemas.Identity);
        }
    }
}
