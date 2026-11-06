using System.Threading.Channels;
using MeetingRoomSystem.Shared.Email;

namespace MeetingRoomSystem.Api.Email
{
    public static class EmailServiceCollectionExtensions
    {
        public static IServiceCollection AddEmailInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            services.Configure<SmtpOptions>(configuration.GetSection(SmtpOptions.SectionName));
            services.AddSingleton(Channel.CreateUnbounded<EmailMessage>());
            services.AddSingleton<IEmailSender, QueuedEmailSender>();
            services.AddHostedService<EmailBackgroundService>();
            return services;
        }
    }
}
