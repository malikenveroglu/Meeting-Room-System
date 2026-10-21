using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;
using BookingEntity = MeetingRoomSystem.Modules.Booking.Entities.Booking;

namespace MeetingRoomSystem.Modules.Booking.Services
{
    internal class BookingAudit : IBookingAudit
    {
        private readonly IBookingsDbContext _context;
        private readonly IHttpContextAccessor _http;
        private readonly ILogger<BookingAudit> _logger;

        public BookingAudit(IBookingsDbContext context, IHttpContextAccessor http, ILogger<BookingAudit> logger)
        {
            _context = context;
            _http = http;
            _logger = logger;
        }

        public async Task RecordAsync(BookingEntity booking, string action, string? details = null)
        {
            try
            {
                var (type, id, name) = ResolveActor();
                var now = DateTime.UtcNow;
                var cleanAction = Trim(action, 200)!;

                _context.BookingHistories.Add(new BookingHistory
                {
                    BookingId = booking.Id,
                    At = now,
                    ActorType = type,
                    ActorId = id,
                    ActorName = Trim(name, 200),
                    Action = cleanAction,
                    Details = Trim(details, 1500),
                });

                booking.LastActorType = type;
                booking.LastActorName = Trim(name, 200);
                booking.LastAction = cleanAction;
                booking.LastChangedAt = now;

                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Bron tarixçəsi yazıla bilmədi: bron {BookingId}, hərəkət {Action}", booking.Id, action);
            }
        }

        private (BookingActorType Type, string? Id, string? Name) ResolveActor()
        {
            var user = _http.HttpContext?.User;
            if (user?.Identity?.IsAuthenticated != true)
                return (BookingActorType.System, null, null);

            var type = user.IsInRole("Admin") ? BookingActorType.Admin : BookingActorType.Customer;
            var id = user.FindFirstValue(ClaimTypes.NameIdentifier);
            var name = user.FindFirstValue(ClaimTypes.Name) ?? user.Identity?.Name;
            return (type, id, name);
        }

        private static string? Trim(string? value, int max)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            value = value.Trim();
            return value.Length <= max ? value : value.Substring(0, max);
        }
    }
}
