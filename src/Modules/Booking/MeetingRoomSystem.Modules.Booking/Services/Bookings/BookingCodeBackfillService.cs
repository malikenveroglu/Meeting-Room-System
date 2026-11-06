using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Modules.Rooms.Entities;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetRoomById;
using BookingEntity = MeetingRoomSystem.Modules.Booking.Entities.Booking;

namespace MeetingRoomSystem.Modules.Booking.Services
{
    internal class BookingCodeBackfillService : BackgroundService
    {
        private static readonly TimeSpan StartupDelay = TimeSpan.FromSeconds(15);

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<BookingCodeBackfillService> _logger;

        public BookingCodeBackfillService(IServiceScopeFactory scopeFactory, ILogger<BookingCodeBackfillService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                await Task.Delay(StartupDelay, stoppingToken);
                await BackfillAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            { }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Köhnə bronlara kod təyin edilə bilmədi.");
            }
        }

        private async Task BackfillAsync(CancellationToken ct)
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<IBookingsDbContext>();
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

            if (!await db.Bookings.AnyAsync(b => b.Code == null, ct))
                return;

            await using var tx = await db.Database.BeginTransactionAsync(ct);
            await db.LockAsync(ct);

            var next = await db.NextNumberAsync(ct);
            var pending = await db.Bookings.Where(b => b.Code == null).OrderBy(b => b.Id).ToListAsync(ct);
            var types = new Dictionary<long, RoomType?>();

            foreach (var booking in pending)
            {
                var prefix = await PrefixOfAsync(booking, types, mediator, ct);
                booking.CodeNumber = next;
                booking.Code = BookingCodes.Format(prefix, next);
                next++;
            }

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            _logger.LogInformation("{Count} köhnə brona kod təyin edildi.", pending.Count);
        }

        private static async Task<char> PrefixOfAsync(
            BookingEntity booking, Dictionary<long, RoomType?> types, IMediator mediator, CancellationToken ct)
        {
            if (CoworkingSubscriptions.IsSubscription(booking))
                return BookingCodes.PrefixOf(RoomType.Coworking);

            if (!types.TryGetValue(booking.RoomId, out var type))
            {
                try
                {
                    type = (await mediator.Send(new GetRoomByIdQuery(booking.RoomId), ct)).Type;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    type = null;
                }

                types[booking.RoomId] = type;
            }

            return type.HasValue
                ? BookingCodes.PrefixOf(type.Value)
                : booking.Type == BookingType.Monthly ? 'O' : 'M';
        }
    }
}
