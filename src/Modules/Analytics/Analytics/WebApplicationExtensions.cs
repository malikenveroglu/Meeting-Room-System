using Microsoft.AspNetCore.Builder;
using MeetingRoomSystem.Modules.Analytics.Endpoints;

namespace MeetingRoomSystem.Modules.Analytics
{
    public static class WebApplicationExtensions
    {
        public static void MapAnalyticsModule(this WebApplication app)
        {
            app.MapAnalyticsEndpoints();
        }
    }
}