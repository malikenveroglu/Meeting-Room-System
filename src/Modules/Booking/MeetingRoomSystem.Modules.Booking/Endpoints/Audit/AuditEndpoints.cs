using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using MeetingRoomSystem.Modules.Booking.Services.Audit;

namespace MeetingRoomSystem.Modules.Booking.Endpoints
{
    public static class AuditEndpoints
    {
        public static void MapAuditEndpoints(this WebApplication app)
        {
            var group = app.MapGroup("/api/audit").WithTags("Audit").RequireAuthorization(p => p.RequireRole("Admin"));

            group.MapGet("/", async (
                IAuditTrail audit, CancellationToken ct,
                string? entityType = null, long? entityId = null, string? entityKey = null, string? action = null, string? search = null,
                DateTime? from = null, DateTime? to = null, int page = 1, int pageSize = 30) =>
                Results.Ok(await audit.ListAsync(entityType, entityId, entityKey, action, search, from, to, page, pageSize, ct)));
        }
    }
}
