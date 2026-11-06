using Microsoft.AspNetCore.Builder;
using MeetingRoomSystem.Modules.Booking.Endpoints;

namespace MeetingRoomSystem.Modules.Booking
{
    public static class WebApplicationExtensions
    {
        public static void MapBookingModule(this WebApplication app)
        {
            app.MapBookingEndpoints();
            app.MapAvailabilityEndpoints();
            app.MapPublicAvailabilityEndpoints();
            app.MapReviewEndpoints();
            app.MapPaymentEndpoints();
            app.MapCoworkingEndpoints();
            app.MapNotificationEndpoints();
            app.MapEventEndpoints();
            app.MapAuditEndpoints();
        }
    }
}