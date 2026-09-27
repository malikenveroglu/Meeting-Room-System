using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MeetingRoomSystem.Modules.Booking.Data;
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

            services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(ServiceCollectionExtensions).Assembly));
            services.AddValidatorsFromAssembly(typeof(ServiceCollectionExtensions).Assembly);

            services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

            return services;
        }
    }
}