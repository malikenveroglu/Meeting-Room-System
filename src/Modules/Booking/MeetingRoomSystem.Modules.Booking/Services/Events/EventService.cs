using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Modules.Booking.Features.Events;
using MeetingRoomSystem.Modules.Booking.Services.Payments;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Booking.Services.Events
{
    public interface IEventService
    {
        int MaxTicketsPerOrder { get; }

        Task<List<EventCardDto>> ListPublicAsync(bool showPrices, CancellationToken ct);

        Task<EventDetailsDto> GetPublicAsync(long eventId, bool showPrices, CancellationToken ct);

        Task<SeatMapDto> GetSeatMapAsync(long eventId, CancellationToken ct);

        Task<EventOrderDto> CreateOrderAsync(
            long eventId, string userId, string userName, string? userEmail, CreateEventOrderRequest request, CancellationToken ct);

        Task<EventOrderDto> GetOrderAsync(long orderId, string userId, bool isAdmin, CancellationToken ct);

        Task<EventOrderCompleteDto> CompleteDemoAsync(long orderId, bool success, string userId, bool isAdmin, CancellationToken ct);

        Task<List<EventTicketDto>> GetMyTicketsAsync(string userId, CancellationToken ct);

        Task<bool> ResendOrderTicketsAsync(long orderId, string userId, bool isAdmin, CancellationToken ct);

        Task<TicketVerifyDto> VerifyTicketAsync(string token, CancellationToken ct);

        Task<int> ReleaseExpiredHoldsAsync(long? eventId, CancellationToken ct);
    }

    internal class EventService : IEventService
    {
        private const int DefaultHoldMinutes = 10;
        private const int MaxPerOrder = 6;

        private readonly IBookingsDbContext _context;
        private readonly IPaymentProvider _provider;
        private readonly IEventNotifier _notifier;
        private readonly IEventTicketTokenService _tokens;
        private readonly IConfiguration _configuration;
        private readonly ILogger<EventService> _logger;

        public EventService(
            IBookingsDbContext context,
            IPaymentProvider provider,
            IEventNotifier notifier,
            IEventTicketTokenService tokens,
            IConfiguration configuration,
            ILogger<EventService> logger)
        {
            _context = context;
            _provider = provider;
            _notifier = notifier;
            _tokens = tokens;
            _configuration = configuration;
            _logger = logger;
        }

        public int MaxTicketsPerOrder => MaxPerOrder;

        private int HoldMinutes =>
            int.TryParse(_configuration["Events:HoldMinutes"], out var v) && v > 0 ? v : DefaultHoldMinutes;


        public async Task<List<EventCardDto>> ListPublicAsync(bool showPrices, CancellationToken ct)
        {
            await ReleaseExpiredHoldsAsync(null, ct);

            var now = BakuClock.Now;
            var events = await _context.Events.AsNoTracking()
                .Where(e => e.Status == EventStatus.Published && e.EndTime >= now)
                .OrderBy(e => e.StartTime)
                .ToListAsync(ct);

            var taken = await TakenCountsAsync(events.Select(e => e.Id).ToList(), ct);

            return events.Select(e =>
            {
                taken.TryGetValue(e.Id, out var t);
                return new EventCardDto(
                    e.Id, e.Code, e.Title, e.Category, e.ImageUrl, e.StartTime, e.EndTime, e.HallName,
                    e.SpeakerName, e.SpeakerTitle, e.OrganizerName, e.Capacity, Math.Max(0, e.Capacity - t),
                    e.EndTime < now, showPrices ? MinPrice(e) : null);
            }).ToList();
        }

        public async Task<EventDetailsDto> GetPublicAsync(long eventId, bool showPrices, CancellationToken ct)
        {
            await ReleaseExpiredHoldsAsync(eventId, ct);

            var e = await _context.Events.AsNoTracking().FirstOrDefaultAsync(x => x.Id == eventId, ct);
            if (e == null || e.Status == EventStatus.Draft)
                throw new NotFoundException("Tədbir tapılmadı.");

            var takenLabels = await TakenLabelsAsync(e.Id, ct);
            var prices = BuildPrices(e, takenLabels, showPrices);
            var now = BakuClock.Now;

            return new EventDetailsDto(
                e.Id, e.Code, e.Title, e.Category, e.Description, e.ProgramText, e.ImageUrl,
                e.StartTime, e.EndTime, e.HallName, e.SpeakerName, e.SpeakerTitle, e.SpeakerBio, e.OrganizerName,
                e.Capacity, Math.Max(0, e.Capacity - takenLabels.Count), e.EndTime < now, e.Status, e.CancelReason, prices, HoldMinutes);
        }

        public async Task<SeatMapDto> GetSeatMapAsync(long eventId, CancellationToken ct)
        {
            await ReleaseExpiredHoldsAsync(eventId, ct);

            var e = await _context.Events.AsNoTracking().FirstOrDefaultAsync(x => x.Id == eventId, ct);
            if (e == null || e.Status == EventStatus.Draft)
                throw new NotFoundException("Tədbir tapılmadı.");

            var taken = await TakenLabelsAsync(e.Id, ct);
            var (canSell, reason) = CanSell(e);

            return new SeatMapDto(
                e.Id, e.Code, e.Title, e.Category, e.StartTime, e.EndTime, e.HallName, e.SpeakerName, e.SpeakerTitle,
                e.Capacity, SeatLayout.Rows(e.Capacity), e.RowCategories,
                e.VipPrice, e.PremiumPrice, e.StandardPrice, taken, canSell, reason, MaxPerOrder, HoldMinutes);
        }


        public async Task<EventOrderDto> CreateOrderAsync(
            long eventId, string userId, string userName, string? userEmail, CreateEventOrderRequest request, CancellationToken ct)
        {
            var seats = request.Seats ?? new List<SeatRequest>();
            if (seats.Count == 0)
                throw new ArgumentException("Ən azı bir yer seçin.");
            if (seats.Count > MaxPerOrder)
                throw new ArgumentException($"Bir sifarişdə ən çox {MaxPerOrder} bilet ala bilərsiniz.");

            var normalized = seats.Select(s => new
            {
                Label = (s.Seat ?? string.Empty).Trim().ToUpperInvariant(),
                Name = NormalizeName(s.HolderName),
            }).ToList();

            if (normalized.Select(s => s.Label).Distinct().Count() != normalized.Count)
                throw new ArgumentException("Eyni yer iki dəfə seçilib.");

            foreach (var s in normalized)
            {
                if (!IsValidHolderName(s.Name))
                    throw new ArgumentException($"{s.Label} yeri üçün ad və soyadı tam daxil edin (ən azı iki söz).");
            }

            var ev = await _context.Events.FirstOrDefaultAsync(e => e.Id == eventId, ct)
                ?? throw new NotFoundException("Tədbir tapılmadı.");

            var (canSell, reason) = CanSell(ev);
            if (!canSell)
                throw new ConflictException(reason ?? "Bu tədbir üçün bilet satışı bağlıdır.");

            var infos = new List<(SeatInfo Seat, string Name)>();
            foreach (var s in normalized)
            {
                var info = SeatLayout.Find(ev.Capacity, ev.RowCategories, s.Label)
                    ?? throw new ArgumentException($"{s.Label} yeri zalın sxemində yoxdur.");
                infos.Add((info, s.Name));
            }

            await using var tx = await _context.Database.BeginTransactionAsync(ct);
            await LockSeatsAsync(ev.Id, ct);

            await ReleaseExpiredHoldsAsync(ev.Id, ct);

            var previous = await _context.EventOrders
                .Where(o => o.EventId == ev.Id && o.UserId == userId && o.Status == EventOrderStatus.Pending)
                .ToListAsync(ct);
            if (previous.Count > 0)
            {
                var previousIds = previous.Select(o => o.Id).ToList();
                var previousTickets = await _context.EventTickets
                    .Where(t => previousIds.Contains(t.OrderId) && t.Status == EventTicketStatus.Held)
                    .ToListAsync(ct);
                foreach (var t in previousTickets) { t.Status = EventTicketStatus.Expired; t.UpdatedAt = DateTime.UtcNow; }
                foreach (var o in previous) { o.Status = EventOrderStatus.Expired; o.FailureReason = "Yeni sifariş verildi."; o.UpdatedAt = DateTime.UtcNow; }
                await _context.SaveChangesAsync(ct);
            }

            var labels = infos.Select(i => i.Seat.Label).ToList();
            var alreadyTaken = await _context.EventTickets
                .Where(t => t.EventId == ev.Id && labels.Contains(t.SeatLabel)
                            && (t.Status == EventTicketStatus.Held || t.Status == EventTicketStatus.Paid))
                .Select(t => t.SeatLabel)
                .ToListAsync(ct);
            if (alreadyTaken.Count > 0)
                throw new ConflictException($"Seçdiyiniz yer artıq tutulub: {string.Join(", ", alreadyTaken)}. Başqa yer seçin.");

            decimal total = 0;
            foreach (var i in infos)
            {
                var price = SeatLayout.PriceOf(ev, i.Seat.Category);
                if (price <= 0)
                    throw new ConflictException($"{i.Seat.Label} yeri üçün qiymət təyin olunmayıb.");
                total += price;
            }

            var order = new EventOrder
            {
                EventId = ev.Id,
                UserId = userId,
                UserName = userName,
                UserEmail = userEmail,
                Status = EventOrderStatus.Pending,
                Amount = total,
                Currency = "AZN",
                Provider = _provider.Name,
                ExpiresAt = DateTime.UtcNow.AddMinutes(HoldMinutes),
            };
            _context.EventOrders.Add(order);
            await _context.SaveChangesAsync(ct);

            var init = await _provider.InitiateAsync(new PaymentInitRequest(
                order.Id, 0, order.Amount, order.Currency, $"{ev.Title} ({ev.Code}) biletləri, sifariş #{order.Id}"), ct);
            order.ProviderReference = init.ProviderReference;

            foreach (var i in infos)
            {
                _context.EventTickets.Add(new EventTicket
                {
                    EventId = ev.Id,
                    OrderId = order.Id,
                    SeatLabel = i.Seat.Label,
                    RowIndex = i.Seat.RowIndex,
                    SeatNumber = i.Seat.Number,
                    Category = i.Seat.Category,
                    Price = SeatLayout.PriceOf(ev, i.Seat.Category),
                    HolderName = i.Name,
                    Status = EventTicketStatus.Held,
                });
            }

            try
            {
                await _context.SaveChangesAsync(ct);
            }
            catch (DbUpdateException)
            {
                throw new ConflictException("Seçdiyiniz yerlərdən biri başqa istifadəçi tərəfindən tutuldu. Xəritəni yeniləyib başqa yer seçin.");
            }

            await tx.CommitAsync(ct);

            return await GetOrderAsync(order.Id, userId, false, ct);
        }

        public async Task<EventOrderDto> GetOrderAsync(long orderId, string userId, bool isAdmin, CancellationToken ct)
        {
            var order = await _context.EventOrders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == orderId, ct)
                ?? throw new NotFoundException("Sifariş tapılmadı.");

            if (order.UserId != userId && !isAdmin)
                throw new ForbiddenException("Bu sifarişə baxmağa icazəniz yoxdur.");

            var ev = await _context.Events.AsNoTracking().FirstAsync(e => e.Id == order.EventId, ct);
            var tickets = await _context.EventTickets.AsNoTracking()
                .Where(t => t.OrderId == order.Id)
                .OrderBy(t => t.RowIndex).ThenBy(t => t.SeatNumber)
                .ToListAsync(ct);

            return new EventOrderDto(
                order.Id, ev.Id, ev.Code, ev.Title, ev.StartTime, ev.HallName, order.Status, order.Amount,
                order.Currency, order.ExpiresAt, _provider.SupportsDemoCompletion,
                tickets.Select(t => ToTicketDto(t, order, ev)).ToList());
        }

        public async Task<EventOrderCompleteDto> CompleteDemoAsync(
            long orderId, bool success, string userId, bool isAdmin, CancellationToken ct)
        {
            if (!_provider.SupportsDemoCompletion)
                throw new ForbiddenException("Demo ödəniş bu mühitdə söndürülüb.");

            var order = await _context.EventOrders.FirstOrDefaultAsync(o => o.Id == orderId, ct)
                ?? throw new NotFoundException("Sifariş tapılmadı.");

            if (order.UserId != userId && !isAdmin)
                throw new ForbiddenException("Bu ödənişi təsdiqləməyə icazəniz yoxdur.");

            if (order.Status != EventOrderStatus.Pending)
                return new EventOrderCompleteDto(order.Id, order.Status);

            var ev = await _context.Events.FirstAsync(e => e.Id == order.EventId, ct);
            var tickets = await _context.EventTickets
                .Where(t => t.OrderId == order.Id && t.Status == EventTicketStatus.Held)
                .OrderBy(t => t.RowIndex).ThenBy(t => t.SeatNumber)
                .ToListAsync(ct);

            if (order.ExpiresAt <= DateTime.UtcNow || tickets.Count == 0)
            {
                Release(order, tickets, EventOrderStatus.Expired, "Ödəniş müddəti bitib.");
                await _context.SaveChangesAsync(ct);
                throw new ConflictException("Ödəniş müddəti bitib, yerlər azad edildi. Yenidən yer seçin.");
            }

            if (ev.Status != EventStatus.Published)
            {
                Release(order, tickets, EventOrderStatus.Failed, "Tədbir artıq satışda deyil.");
                await _context.SaveChangesAsync(ct);
                throw new ConflictException("Bu tədbir üçün bilet satışı dayandırılıb.");
            }

            if (!success)
            {
                Release(order, tickets, EventOrderStatus.Failed, "Ödəniş uğursuz oldu və ya ləğv edildi (demo).");
                await _context.SaveChangesAsync(ct);
                return new EventOrderCompleteDto(order.Id, order.Status);
            }

            order.Status = EventOrderStatus.Paid;
            order.PaidAt = DateTime.UtcNow;
            order.UpdatedAt = DateTime.UtcNow;

            foreach (var t in tickets)
            {
                t.Status = EventTicketStatus.Paid;
                t.TicketNo = $"{EventCodes.Compact(ev.Code)}-{t.Id:D5}";
                t.UpdatedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync(ct);

            await _notifier.TicketsPurchasedAsync(ev, order, tickets);

            return new EventOrderCompleteDto(order.Id, order.Status);
        }

        public async Task<List<EventTicketDto>> GetMyTicketsAsync(string userId, CancellationToken ct)
        {
            var rows = await (
                from t in _context.EventTickets.AsNoTracking()
                join o in _context.EventOrders.AsNoTracking() on t.OrderId equals o.Id
                join e in _context.Events.AsNoTracking() on t.EventId equals e.Id
                where o.UserId == userId && (t.Status == EventTicketStatus.Paid || t.Status == EventTicketStatus.Cancelled)
                orderby e.StartTime descending, t.Id
                select new { t, o, e }).ToListAsync(ct);

            return rows.Select(r => ToTicketDto(r.t, r.o, r.e)).ToList();
        }

        public async Task<bool> ResendOrderTicketsAsync(long orderId, string userId, bool isAdmin, CancellationToken ct)
        {
            var order = await _context.EventOrders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == orderId, ct)
                ?? throw new NotFoundException("Sifariş tapılmadı.");

            if (order.UserId != userId && !isAdmin)
                throw new ForbiddenException("Bu sifarişə baxmağa icazəniz yoxdur.");

            if (order.Status != EventOrderStatus.Paid)
                throw new ConflictException("Yalnız ödənilmiş sifarişin biletləri göndərilə bilər.");

            var ev = await _context.Events.AsNoTracking().FirstAsync(e => e.Id == order.EventId, ct);
            if (ev.Status == EventStatus.Cancelled)
                throw new ConflictException("Tədbir ləğv olunub.");

            var tickets = await _context.EventTickets.AsNoTracking()
                .Where(t => t.OrderId == order.Id && t.Status == EventTicketStatus.Paid)
                .OrderBy(t => t.RowIndex).ThenBy(t => t.SeatNumber)
                .ToListAsync(ct);

            return await _notifier.ResendTicketsAsync(ev, order, tickets);
        }

        public async Task<TicketVerifyDto> VerifyTicketAsync(string token, CancellationToken ct)
        {
            if (!_tokens.TryReadToken(token, out var ticketId))
                return new TicketVerifyDto("invalid", null, null, null, null, null, null, null, null);

            var row = await (
                from t in _context.EventTickets.AsNoTracking()
                join e in _context.Events.AsNoTracking() on t.EventId equals e.Id
                where t.Id == ticketId
                select new { t, e }).FirstOrDefaultAsync(ct);

            if (row == null)
                return new TicketVerifyDto("invalid", null, null, null, null, null, null, null, null);

            var state = row.t.Status != EventTicketStatus.Paid || row.e.Status == EventStatus.Cancelled
                ? "cancelled"
                : row.t.CheckedInAt != null ? "used" : "valid";

            return new TicketVerifyDto(
                state, row.e.Code, row.e.Title, row.e.StartTime, row.e.HallName, row.t.SeatLabel,
                SeatLayout.CategoryName(row.t.Category), row.t.TicketNo, row.t.CheckedInAt);
        }

        public async Task<int> ReleaseExpiredHoldsAsync(long? eventId, CancellationToken ct)
        {
            var now = DateTime.UtcNow;

            var orders = await _context.EventOrders
                .Where(o => o.Status == EventOrderStatus.Pending && o.ExpiresAt <= now
                            && (eventId == null || o.EventId == eventId))
                .ToListAsync(ct);

            if (orders.Count == 0) return 0;

            var ids = orders.Select(o => o.Id).ToList();
            var tickets = await _context.EventTickets
                .Where(t => ids.Contains(t.OrderId) && t.Status == EventTicketStatus.Held)
                .ToListAsync(ct);

            foreach (var o in orders)
            {
                o.Status = EventOrderStatus.Expired;
                o.FailureReason = "Ödəniş müddəti bitib.";
                o.UpdatedAt = DateTime.UtcNow;
            }

            foreach (var t in tickets)
            {
                t.Status = EventTicketStatus.Expired;
                t.UpdatedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync(ct);
            return orders.Count;
        }

        // ---------- Köməkçilər ----------

        private static void Release(EventOrder order, List<EventTicket> tickets, EventOrderStatus status, string reason)
        {
            order.Status = status;
            order.FailureReason = reason;
            order.UpdatedAt = DateTime.UtcNow;
            foreach (var t in tickets)
            {
                t.Status = EventTicketStatus.Expired;
                t.UpdatedAt = DateTime.UtcNow;
            }
        }

        private async Task LockSeatsAsync(long eventId, CancellationToken ct)
        {
            var resource = $"event-seats-{eventId}";
            await _context.Database.ExecuteSqlInterpolatedAsync($@"
                DECLARE @r int;
                EXEC @r = sp_getapplock
                    @Resource = {resource},
                    @LockMode = 'Exclusive',
                    @LockOwner = 'Transaction',
                    @LockTimeout = 10000;
                IF @r < 0 THROW 50004, 'Yerlər üçün kilid alına bilmədi, yenidən cəhd edin.', 1;", ct);
        }

        private static (bool CanSell, string? Reason) CanSell(Event e)
        {
            if (e.Status == EventStatus.Cancelled) return (false, "Tədbir ləğv edilib.");
            if (e.Status != EventStatus.Published) return (false, "Bu tədbir üçün satış hələ açılmayıb.");
            if (e.StartTime <= BakuClock.Now) return (false, "Tədbir başlayıb, bilet satışı bağlanıb.");
            return (true, null);
        }

        private async Task<Dictionary<long, int>> TakenCountsAsync(List<long> eventIds, CancellationToken ct)
        {
            if (eventIds.Count == 0) return new Dictionary<long, int>();

            var groups = await _context.EventTickets.AsNoTracking()
                .Where(t => eventIds.Contains(t.EventId)
                            && (t.Status == EventTicketStatus.Held || t.Status == EventTicketStatus.Paid))
                .GroupBy(t => t.EventId)
                .Select(g => new { EventId = g.Key, Count = g.Count() })
                .ToListAsync(ct);

            return groups.ToDictionary(g => g.EventId, g => g.Count);
        }

        private async Task<List<string>> TakenLabelsAsync(long eventId, CancellationToken ct) =>
            await _context.EventTickets.AsNoTracking()
                .Where(t => t.EventId == eventId
                            && (t.Status == EventTicketStatus.Held || t.Status == EventTicketStatus.Paid))
                .Select(t => t.SeatLabel)
                .ToListAsync(ct);

        private static decimal? MinPrice(Event e)
        {
            var used = e.RowCategories.Distinct().Select(c => SeatLayout.PriceOf(e, SeatLayout.CategoryOf(c))).Where(p => p > 0).ToList();
            return used.Count == 0 ? null : used.Min();
        }

        private static List<EventPriceDto> BuildPrices(Event e, List<string> taken, bool showPrices)
        {
            var seats = SeatLayout.All(e.Capacity, e.RowCategories).ToList();
            var takenSet = taken.ToHashSet();
            var result = new List<EventPriceDto>();

            foreach (var (key, category) in new[] { ("V", SeatCategory.Vip), ("P", SeatCategory.Premium), ("S", SeatCategory.Standard) })
            {
                var inCategory = seats.Where(s => s.Category == category).ToList();
                if (inCategory.Count == 0) continue;

                result.Add(new EventPriceDto(
                    SeatLayout.CategoryName(category), key,
                    showPrices ? SeatLayout.PriceOf(e, category) : null,
                    inCategory.Count(s => !takenSet.Contains(s.Label)),
                    inCategory.Count));
            }

            return result;
        }

        private static string NormalizeName(string? value) =>
            string.Join(' ', (value ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

        private static bool IsValidHolderName(string name)
        {
            if (name.Length is < 5 or > 150) return false;
            var words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return words.Length >= 2 && words.All(w => w.Length >= 2);
        }

        private EventTicketDto ToTicketDto(EventTicket t, EventOrder o, Event e) => new(
            t.Id, o.Id, e.Id, e.Code, e.Title, e.ImageUrl, e.StartTime, e.EndTime, e.HallName,
            t.SeatLabel, t.RowIndex, t.SeatNumber, SeatLayout.CategoryName(t.Category), t.Price, t.HolderName,
            t.TicketNo, t.Status, t.CheckedInAt, o.PaidAt, o.ProviderReference,
            e.Status == EventStatus.Cancelled, e.EndTime < BakuClock.Now, _tokens.CreateToken(t.Id));
    }
}
