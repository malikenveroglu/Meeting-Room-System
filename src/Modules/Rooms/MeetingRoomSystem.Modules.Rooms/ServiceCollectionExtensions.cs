using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MeetingRoomSystem.Modules.Rooms.Data;
using MeetingRoomSystem.Shared.Behaviors;

namespace MeetingRoomSystem.Modules.Rooms
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddRoomsModule(this IServiceCollection services, string connectionString)
        {
            services.AddDbContext<RoomsDbContext>(options =>
                options.UseSqlServer(connectionString, sql =>
                {
                    sql.MigrationsHistoryTable("__EFMigrationsHistory", DbSchemas.Rooms);
                }));

            services.AddScoped<IRoomsDbContext>(sp => sp.GetRequiredService<RoomsDbContext>());

            services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(ServiceCollectionExtensions).Assembly));
            services.AddValidatorsFromAssembly(typeof(ServiceCollectionExtensions).Assembly);
            services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

            return services;
        }
    }
}
