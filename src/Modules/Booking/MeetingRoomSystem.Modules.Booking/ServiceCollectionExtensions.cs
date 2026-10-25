using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Services;
using MeetingRoomSystem.Modules.Booking.Services.Audit;
using MeetingRoomSystem.Modules.Booking.Services.Coworking;
using MeetingRoomSystem.Modules.Booking.Services.Events;
using MeetingRoomSystem.Modules.Booking.Services.Notifications;
using MeetingRoomSystem.Modules.Booking.Services.Payments;
using MeetingRoomSystem.Shared.Behaviors;

namespace MeetingRoomSystem.Modules.Booking
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddBookingModule(this IServiceCollection services, string connectionString)
        {
            services.AddDbContext<BookingsDbContext>(options =>
                options.UseSqlServer(connectionString, sql =>
                {
                    sql.MigrationsHistoryTable("__EFMigrationsHistory", DbSchemas.Booking);
                }));

            services.AddScoped<IBookingsDbContext>(sp => sp.GetRequiredService<BookingsDbContext>());

            services.AddHttpContextAccessor();
            services.AddScoped<IBookingAudit, BookingAudit>();
            services.AddScoped<IAuditTrail, AuditTrail>();
            services.AddScoped<IBookingNotifier, BookingNotifier>();

            services.AddSingleton<ICoworkingQrService, CoworkingQrService>();

            services.AddScoped<INotificationService, NotificationService>();
            services.AddHostedService<SubscriptionExpiryReminderService>();
            services.AddHostedService<NotificationCleanupService>();

            services.AddSingleton<IPaymentProvider, DemoPaymentProvider>();
            services.AddScoped<IPaymentService, PaymentService>();
            services.AddScoped<IBookingChangeService, BookingChangeService>();
            services.AddHostedService<UnpaidBookingExpiryService>();
            services.AddHostedService<BookingCodeBackfillService>();

            services.AddSingleton<IEventTicketTokenService, EventTicketTokenService>();
            services.AddScoped<IEventNotifier, EventNotifier>();
            services.AddScoped<IEventService, EventService>();
            services.AddScoped<IEventAdminService, EventAdminService>();
            services.AddHostedService<EventHoldExpiryService>();

            services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(ServiceCollectionExtensions).Assembly));
            services.AddValidatorsFromAssembly(typeof(ServiceCollectionExtensions).Assembly);

            return services;
        }
    }
}