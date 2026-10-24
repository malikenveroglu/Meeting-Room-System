using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MeetingRoomSystem.Modules.Booking.Entities;

namespace MeetingRoomSystem.Modules.Booking.Data.Configurations
{
    public class EventConfiguration : IEntityTypeConfiguration<Event>
    {
        public void Configure(EntityTypeBuilder<Event> builder)
        {
            builder.ToTable("Events");
            builder.HasKey(e => e.Id);

            builder.Property(e => e.Code).IsRequired().HasMaxLength(20);
            builder.Property(e => e.Title).IsRequired().HasMaxLength(200);
            builder.Property(e => e.Category).IsRequired().HasMaxLength(40);
            builder.Property(e => e.Description).HasMaxLength(4000);
            builder.Property(e => e.ProgramText).HasMaxLength(2000);
            builder.Property(e => e.SpeakerName).IsRequired().HasMaxLength(150);
            builder.Property(e => e.SpeakerTitle).HasMaxLength(200);
            builder.Property(e => e.SpeakerBio).HasMaxLength(1500);
            builder.Property(e => e.OrganizerName).IsRequired().HasMaxLength(200);
            builder.Property(e => e.OrganizerContact).HasMaxLength(300);
            builder.Property(e => e.ImageUrl).HasMaxLength(500);
            builder.Property(e => e.HallName).IsRequired().HasMaxLength(200);
            builder.Property(e => e.LayoutKey).IsRequired().HasMaxLength(30);
            builder.Property(e => e.RowCategories).IsRequired().HasMaxLength(40);
            builder.Property(e => e.CancelReason).HasMaxLength(500);
            builder.Property(e => e.CreatedByAdminId).IsRequired().HasMaxLength(450);

            builder.Property(e => e.VipPrice).HasColumnType("decimal(10,2)");
            builder.Property(e => e.PremiumPrice).HasColumnType("decimal(10,2)");
            builder.Property(e => e.StandardPrice).HasColumnType("decimal(10,2)");

            builder.Property(e => e.Status).IsRequired();
            builder.Property(e => e.CreatedAt).IsRequired().HasDefaultValueSql("GETUTCDATE()");

            builder.HasIndex(e => e.Code).IsUnique();
            builder.HasIndex(e => e.CodeNumber).IsUnique();
            builder.HasIndex(e => e.StartTime);
            builder.HasIndex(e => e.Status);
        }
    }

    public class EventOrderConfiguration : IEntityTypeConfiguration<EventOrder>
    {
        public void Configure(EntityTypeBuilder<EventOrder> builder)
        {
            builder.ToTable("EventOrders");
            builder.HasKey(o => o.Id);

            builder.Property(o => o.UserId).IsRequired().HasMaxLength(450);
            builder.Property(o => o.UserName).IsRequired().HasMaxLength(200);
            builder.Property(o => o.UserEmail).HasMaxLength(256);
            builder.Property(o => o.Amount).HasColumnType("decimal(10,2)");
            builder.Property(o => o.RefundedAmount).HasColumnType("decimal(10,2)");
            builder.Property(o => o.Currency).IsRequired().HasMaxLength(3);
            builder.Property(o => o.Provider).IsRequired().HasMaxLength(50);
            builder.Property(o => o.ProviderReference).HasMaxLength(200);
            builder.Property(o => o.FailureReason).HasMaxLength(500);
            builder.Property(o => o.Status).IsRequired();
            builder.Property(o => o.CreatedAt).IsRequired().HasDefaultValueSql("GETUTCDATE()");

            builder.HasOne<Event>()
                .WithMany()
                .HasForeignKey(o => o.EventId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(o => o.EventId);
            builder.HasIndex(o => o.UserId);
            builder.HasIndex(o => new { o.Status, o.ExpiresAt });
        }
    }

    public class EventTicketConfiguration : IEntityTypeConfiguration<EventTicket>
    {
        public void Configure(EntityTypeBuilder<EventTicket> builder)
        {
            builder.ToTable("EventTickets");
            builder.HasKey(t => t.Id);

            builder.Property(t => t.SeatLabel).IsRequired().HasMaxLength(10);
            builder.Property(t => t.HolderName).IsRequired().HasMaxLength(150);
            builder.Property(t => t.TicketNo).HasMaxLength(30);
            builder.Property(t => t.CheckedInBy).HasMaxLength(200);
            builder.Property(t => t.Price).HasColumnType("decimal(10,2)");
            builder.Property(t => t.Category).IsRequired();
            builder.Property(t => t.Status).IsRequired();
            builder.Property(t => t.CreatedAt).IsRequired().HasDefaultValueSql("GETUTCDATE()");

            builder.HasOne<Event>()
                .WithMany()
                .HasForeignKey(t => t.EventId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<EventOrder>()
                .WithMany()
                .HasForeignKey(t => t.OrderId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(t => new { t.EventId, t.SeatLabel })
                .IsUnique()
                .HasFilter("[Status] IN (1, 2)");

            builder.HasIndex(t => t.OrderId);
            builder.HasIndex(t => t.TicketNo);
        }
    }
}
