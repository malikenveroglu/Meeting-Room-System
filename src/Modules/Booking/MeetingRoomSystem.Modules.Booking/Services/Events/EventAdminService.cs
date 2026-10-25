using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Modules.Booking.Features.Events;
using MeetingRoomSystem.Modules.Booking.Services.Audit;
using MeetingRoomSystem.Modules.Booking.Services.Payments;
using MeetingRoomSystem.Modules.Rooms.Entities;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetRoomById;
using MeetingRoomSystem.Shared.Contracts;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Booking.Services.Events
{
    public interface IEventAdminService
    {
        Task<AdminEventListDto> ListAsync(
            string? search, EventStatus? status, DateTime? from, DateTime? to, int page, int pageSize, CancellationToken ct);

        Task<AdminEventDetailsDto> GetAsync(long id, CancellationToken ct);

        Task<AdminEventDetailsDto> CreateAsync(SaveEventRequest request, string adminId, string adminName, CancellationToken ct);

        Task<AdminEventDetailsDto> UpdateAsync(long id, SaveEventRequest request, CancellationToken ct);

        Task SetImageAsync(long id, string? imageUrl, CancellationToken ct);

        Task<string?> GetImageUrlAsync(long id, CancellationToken ct);

        Task<AdminEventDetailsDto> CancelAsync(long id, string? reason, CancellationToken ct);

        Task<CheckInResultDto> CheckInAsync(long eventId, CheckInRequest request, string adminName, CancellationToken ct);

        Task<CheckInResultDto> UndoCheckInAsync(long eventId, long ticketId, CancellationToken ct);

        Task<EventRevenueDto> GetRevenueAsync(DateTime? from, DateTime? to, CancellationToken ct);
    }

    internal class EventAdminService : IEventAdminService
    {
        public static readonly string[] Categories = { "Brifinq", "Panel", "Master-klas", "Seminar", "Digər" };

        private readonly IBookingsDbContext _context;
        private readonly IMediator _mediator;
        private readonly IPaymentProvider _provider;
        private readonly IEventNotifier _notifier;
        private readonly IEventTicketTokenService _tokens;
        private readonly IEventService _events;
        private readonly IAuditTrail _audit;
        private readonly ILogger<EventAdminService> _logger;

        public EventAdminService(
            IBookingsDbContext context,
            IMediator mediator,
            IPaymentProvider provider,
            IEventNotifier notifier,
            IEventTicketTokenService tokens,
            IEventService events,
            IAuditTrail audit,
            ILogger<EventAdminService> logger)
        {
            _context = context;
            _mediator = mediator;
            _provider = provider;
            _notifier = notifier;
            _tokens = tokens;
            _events = events;
            _audit = audit;
            _logger = logger;
        }


        public async Task<AdminEventListDto> ListAsync(
            string? search, EventStatus? status, DateTime? from, DateTime? to, int page, int pageSize, CancellationToken ct)
        {
            await _events.ReleaseExpiredHoldsAsync(null, ct);

            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 100);

            var query = _context.Events.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                query = query.Where(e => e.Code.Contains(s) || e.Title.Contains(s)
                                         || e.SpeakerName.Contains(s) || e.OrganizerName.Contains(s));
            }

            if (status.HasValue) query = query.Where(e => e.Status == status.Value);
            if (from.HasValue) query = query.Where(e => e.StartTime >= from.Value);
            if (to.HasValue) query = query.Where(e => e.StartTime <= to.Value);

            var total = await query.CountAsync(ct);

            var events = await query
                .OrderByDescending(e => e.StartTime)
                .ThenByDescending(e => e.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(ct);

            var stats = await StatsAsync(events.Select(e => e.Id).ToList(), ct);
            var now = BakuClock.Now;

            var items = events.Select(e =>
            {
                stats.TryGetValue(e.Id, out var st);
                var (our, org) = Split(e, st.Gross);
                return new AdminEventListItemDto(
                    e.Id, e.Code, e.Title, e.Category, e.StartTime, e.EndTime, e.HallName, e.RoomId, e.Capacity,
                    st.Sold, st.Held, st.CheckedIn, st.Gross, our, org, e.Status, e.EndTime < now);
            }).ToList();

            var allEvents = await query.Select(e => new { e.Id, e.OrganizerSharePercent }).ToListAsync(ct);
            var allStats = await StatsAsync(allEvents.Select(e => e.Id).ToList(), ct);
            decimal totalGross = 0, totalOur = 0;
            foreach (var e in allEvents)
            {
                allStats.TryGetValue(e.Id, out var st);
                totalGross += st.Gross;
                totalOur += Round2(st.Gross * (100 - e.OrganizerSharePercent) / 100m);
            }

            return new AdminEventListDto(items, total, page, pageSize, totalGross, totalOur);
        }


        public async Task<AdminEventDetailsDto> GetAsync(long id, CancellationToken ct)
        {
            await _events.ReleaseExpiredHoldsAsync(id, ct);

            var e = await _context.Events.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct)
                ?? throw new NotFoundException("Tədbir tapılmadı.");

            var stats = await StatsAsync(new List<long> { e.Id }, ct);
            stats.TryGetValue(e.Id, out var st);
            var (our, org) = Split(e, st.Gross);

            var tickets = await (
                from t in _context.EventTickets.AsNoTracking()
                join o in _context.EventOrders.AsNoTracking() on t.OrderId equals o.Id
                where t.EventId == e.Id && (t.Status == EventTicketStatus.Paid || t.Status == EventTicketStatus.Cancelled)
                orderby t.RowIndex, t.SeatNumber
                select new { t, o }).ToListAsync(ct);

            var attendees = tickets.Select(x => new EventAttendeeDto(
                x.t.Id, x.t.TicketNo, x.t.SeatLabel, SeatLayout.CategoryName(x.t.Category), x.t.HolderName,
                x.o.UserName, x.o.UserEmail, x.t.Price, x.t.Status, x.t.CheckedInAt, x.o.Id, x.o.PaidAt)).ToList();

            var takenLabels = await _context.EventTickets.AsNoTracking()
                .Where(t => t.EventId == e.Id && (t.Status == EventTicketStatus.Held || t.Status == EventTicketStatus.Paid))
                .Select(t => t.SeatLabel)
                .ToListAsync(ct);

            var seats = SeatLayout.All(e.Capacity, e.RowCategories).ToList();
            var paid = tickets.Where(x => x.t.Status == EventTicketStatus.Paid).Select(x => x.t).ToList();
            var categories = new List<AdminEventCategoryStatDto>();
            foreach (var (key, category) in new[] { ("V", SeatCategory.Vip), ("P", SeatCategory.Premium), ("S", SeatCategory.Standard) })
            {
                var total = seats.Count(s => s.Category == category);
                if (total == 0) continue;
                var sold = paid.Where(t => t.Category == category).ToList();
                categories.Add(new AdminEventCategoryStatDto(
                    SeatLayout.CategoryName(category), key, SeatLayout.PriceOf(e, category), total, sold.Count, sold.Sum(t => t.Price)));
            }

            return new AdminEventDetailsDto(
                e.Id, e.Code, e.Title, e.Category, e.Description, e.ProgramText, e.SpeakerName, e.SpeakerTitle, e.SpeakerBio,
                e.OrganizerName, e.OrganizerContact, e.ImageUrl, e.RoomId, e.HallName, e.HallBookingId,
                e.StartTime, e.EndTime, e.Capacity, SeatLayout.Rows(e.Capacity), e.RowCategories,
                e.VipPrice, e.PremiumPrice, e.StandardPrice, e.OrganizerSharePercent, e.Status, e.CancelReason,
                e.EndTime < BakuClock.Now, st.Sold, st.Held, st.CheckedIn, st.Gross, our, org,
                takenLabels.Count > 0, categories, attendees, takenLabels);
        }


        public async Task<AdminEventDetailsDto> CreateAsync(
            SaveEventRequest request, string adminId, string adminName, CancellationToken ct)
        {
            var room = await _mediator.Send(new GetRoomByIdQuery(request.RoomId), ct);
            var data = Validate(request, room.Type, room.Capacity, isNew: true);

            await using var tx = await _context.BeginAsync(room.Id, ct);

            await EnsureHallFreeAsync(room.Id, data.StartTime, data.EndTime, null, ct);

            var ev = new Event
            {
                RoomId = room.Id,
                HallName = room.Name,
                CreatedByAdminId = adminId,
                Status = request.Publish ? EventStatus.Published : EventStatus.Draft,
                LayoutKey = SeatLayout.DefaultLayoutKey,
            };
            Apply(ev, data);

            await _context.AssignAsync(ev, ct);

            var booking = new Entities.Booking
            {
                RoomId = room.Id,
                RoomName = room.Name,
                OrganiserId = adminId,
                OrganiserName = adminName,
                Title = $"Tədbir {ev.Code}: {ev.Title}",
                StartTime = ev.StartTime,
                EndTime = ev.EndTime,
                Type = BookingType.Hourly,
                TotalPrice = 0m,
                Status = BookingStatus.Confirmed,
                PaymentStatus = BookingPaymentStatus.NotRequired,
                Note = $"Tədbir: {ev.Code}. Zal bilet satışlı tədbir üçün bağlanıb.",
            };
            await _context.AssignAsync(booking, RoomType.ConferenceHall, ct);
            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync(ct);

            ev.HallBookingId = booking.Id;
            _context.Events.Add(ev);
            await _context.SaveChangesAsync(ct);

            await tx.CommitAsync(ct);

            var created = new AuditChangeList();
            Diff(created, null, EventSnap.Take(ev));
            await _audit.RecordAsync(AuditEntityTypes.Event, ev.Id, EventLabel(ev), AuditActions.Created, created.Items, ct);

            return await GetAsync(ev.Id, ct);
        }


        public async Task<AdminEventDetailsDto> UpdateAsync(long id, SaveEventRequest request, CancellationToken ct)
        {
            var ev = await _context.Events.FirstOrDefaultAsync(e => e.Id == id, ct)
                ?? throw new NotFoundException("Tədbir tapılmadı.");

            if (ev.Status == EventStatus.Cancelled)
                throw new ConflictException("Ləğv edilmiş tədbir dəyişdirilə bilməz.");

            var before = EventSnap.Take(ev);

            var hasSales = await _context.EventTickets.AnyAsync(
                t => t.EventId == id && (t.Status == EventTicketStatus.Held || t.Status == EventTicketStatus.Paid), ct);

            var room = await _mediator.Send(new GetRoomByIdQuery(request.RoomId), ct);
            var data = Validate(request, room.Type, room.Capacity, isNew: false);

            var structureChanged =
                ev.RoomId != room.Id
                || ev.StartTime != data.StartTime
                || ev.EndTime != data.EndTime
                || ev.Capacity != data.Capacity
                || ev.RowCategories != data.RowCategories
                || ev.VipPrice != data.VipPrice
                || ev.PremiumPrice != data.PremiumPrice
                || ev.StandardPrice != data.StandardPrice
                || ev.OrganizerSharePercent != data.OrganizerSharePercent;

            if (hasSales && structureChanged)
                throw new ConflictException(
                    "Bilet satışı başlayıb: zal, vaxt, tutum, sıra kateqoriyaları, qiymətlər və pay dəyişdirilə bilməz. Yalnız təsvir, natiq və proqram dəyişdirilə bilər.");

            if (!hasSales && structureChanged)
            {
                await using var tx = await _context.BeginAsync(room.Id, ct);

                await EnsureHallFreeAsync(room.Id, data.StartTime, data.EndTime, ev.HallBookingId, ct);

                ev.RoomId = room.Id;
                ev.HallName = room.Name;
                Apply(ev, data);

                if (ev.HallBookingId.HasValue)
                {
                    var booking = await _context.Bookings.FirstOrDefaultAsync(b => b.Id == ev.HallBookingId.Value, ct);
                    if (booking != null)
                    {
                        booking.RoomId = room.Id;
                        booking.RoomName = room.Name;
                        booking.StartTime = ev.StartTime;
                        booking.EndTime = ev.EndTime;
                        booking.Title = $"Tədbir {ev.Code}: {ev.Title}";
                        booking.UpdatedAt = DateTime.UtcNow;
                    }
                }

                ev.UpdatedAt = DateTime.UtcNow;
                ApplyStatus(ev, request.Publish, hasSales);
                await _context.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
            }
            else
            {
                ApplyText(ev, data);
                ev.UpdatedAt = DateTime.UtcNow;
                ApplyStatus(ev, request.Publish, hasSales);

                if (ev.HallBookingId.HasValue)
                {
                    var booking = await _context.Bookings.FirstOrDefaultAsync(b => b.Id == ev.HallBookingId.Value, ct);
                    if (booking != null)
                    {
                        booking.Title = $"Tədbir {ev.Code}: {ev.Title}";
                        booking.UpdatedAt = DateTime.UtcNow;
                    }
                }

                await _context.SaveChangesAsync(ct);
            }

            var changes = new AuditChangeList();
            Diff(changes, before, EventSnap.Take(ev));
            if (changes.Count > 0)
                await _audit.RecordAsync(AuditEntityTypes.Event, ev.Id, EventLabel(ev), AuditActions.Updated, changes.Items, ct);

            return await GetAsync(ev.Id, ct);
        }

        public async Task SetImageAsync(long id, string? imageUrl, CancellationToken ct)
        {
            var ev = await _context.Events.FirstOrDefaultAsync(e => e.Id == id, ct)
                ?? throw new NotFoundException("Tədbir tapılmadı.");

            var hadImage = !string.IsNullOrWhiteSpace(ev.ImageUrl);
            ev.ImageUrl = imageUrl;
            ev.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(ct);

            var hasImage = !string.IsNullOrWhiteSpace(imageUrl);
            var imageChange = new AuditChangeList()
                .Diff("Şəkil", hadImage ? "var" : "yoxdur", hasImage ? (hadImage ? "dəyişdirildi" : "əlavə edildi") : "silindi");
            if (hadImage != hasImage || hasImage)
                await _audit.RecordAsync(AuditEntityTypes.Event, ev.Id, EventLabel(ev), AuditActions.ImageChanged, imageChange.Items, ct);
        }

        public async Task<string?> GetImageUrlAsync(long id, CancellationToken ct)
        {
            var row = await _context.Events.AsNoTracking()
                .Where(e => e.Id == id)
                .Select(e => new { e.ImageUrl })
                .FirstOrDefaultAsync(ct);

            return row?.ImageUrl;
        }


        public async Task<AdminEventDetailsDto> CancelAsync(long id, string? reason, CancellationToken ct)
        {
            var ev = await _context.Events.FirstOrDefaultAsync(e => e.Id == id, ct)
                ?? throw new NotFoundException("Tədbir tapılmadı.");

            if (ev.Status == EventStatus.Cancelled)
                throw new ConflictException("Tədbir artıq ləğv edilib.");

            var cleanReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
            if (cleanReason is { Length: > 500 })
                throw new ArgumentException("Səbəb 500 simvoldan uzun ola bilməz.");

            var oldStatus = ev.Status;
            ev.Status = EventStatus.Cancelled;
            ev.CancelReason = cleanReason;
            ev.CancelledAt = DateTime.UtcNow;
            ev.UpdatedAt = DateTime.UtcNow;

            if (ev.HallBookingId.HasValue)
            {
                var booking = await _context.Bookings.FirstOrDefaultAsync(b => b.Id == ev.HallBookingId.Value, ct);
                if (booking != null && booking.Status != BookingStatus.Cancelled)
                {
                    booking.Status = BookingStatus.Cancelled;
                    booking.RejectionReason = "Tədbir ləğv edildi.";
                    booking.UpdatedAt = DateTime.UtcNow;
                }
            }

            var orders = await _context.EventOrders
                .Where(o => o.EventId == id && (o.Status == EventOrderStatus.Paid || o.Status == EventOrderStatus.Pending))
                .ToListAsync(ct);
            var orderIds = orders.Select(o => o.Id).ToList();
            var tickets = await _context.EventTickets
                .Where(t => orderIds.Contains(t.OrderId)
                            && (t.Status == EventTicketStatus.Paid || t.Status == EventTicketStatus.Held))
                .ToListAsync(ct);

            var refunds = new List<(EventOrder Order, decimal Amount)>();

            foreach (var order in orders)
            {
                var orderTickets = tickets.Where(t => t.OrderId == order.Id).ToList();

                if (order.Status == EventOrderStatus.Pending)
                {
                    order.Status = EventOrderStatus.Expired;
                    order.FailureReason = "Tədbir ləğv edildi.";
                    order.UpdatedAt = DateTime.UtcNow;
                    foreach (var t in orderTickets) { t.Status = EventTicketStatus.Expired; t.UpdatedAt = DateTime.UtcNow; }
                    continue;
                }

                var result = await _provider.RefundAsync(order.ProviderReference ?? string.Empty, order.Amount, ct);
                foreach (var t in orderTickets) { t.Status = EventTicketStatus.Cancelled; t.UpdatedAt = DateTime.UtcNow; }

                if (result.Success)
                {
                    order.Status = EventOrderStatus.Refunded;
                    order.RefundedAmount = order.Amount;
                    order.RefundedAt = DateTime.UtcNow;
                    refunds.Add((order, order.Amount));
                }
                else
                {
                    order.FailureReason = "Tədbir ləğv edildi, geri ödəniş icra olunmayıb: " + (result.Error ?? "naməlum xəta");
                    _logger.LogWarning("Tədbir {Code} ləğvində geri ödəniş alınmadı: sifariş {OrderId}", ev.Code, order.Id);
                }

                order.UpdatedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync(ct);

            var cancelChanges = new AuditChangeList()
                .Diff("Status", oldStatus, EventStatus.Cancelled)
                .Diff("Səbəb", null, cleanReason)
                .Diff("Geri qaytarılan sifariş", null, refunds.Count == 0 ? null : refunds.Count);
            await _audit.RecordAsync(AuditEntityTypes.Event, ev.Id, EventLabel(ev), AuditActions.Cancelled, cancelChanges.Items, ct);

            foreach (var (order, amount) in refunds)
                await _notifier.EventCancelledAsync(ev, order, amount, cleanReason);

            return await GetAsync(id, ct);
        }


        public async Task<CheckInResultDto> CheckInAsync(long eventId, CheckInRequest request, string adminName, CancellationToken ct)
        {
            long ticketId;

            if (request.TicketId.HasValue)
            {
                ticketId = request.TicketId.Value;
            }
            else
            {
                var token = ExtractToken(request.Token);
                if (!_tokens.TryReadToken(token, out ticketId))
                    return Result("invalid", "QR kod tanınmadı. Bu bilet sistemə aid deyil.");
            }

            var ev = await _context.Events.AsNoTracking().FirstOrDefaultAsync(e => e.Id == eventId, ct)
                ?? throw new NotFoundException("Tədbir tapılmadı.");

            var ticket = await _context.EventTickets.AsNoTracking().FirstOrDefaultAsync(t => t.Id == ticketId, ct);
            if (ticket == null)
                return Result("invalid", "Bilet tapılmadı.");

            if (ticket.EventId != eventId)
                return Result("wrong-event", "Bu bilet başqa tədbirə aiddir.", ticket);

            if (ev.Status == EventStatus.Cancelled)
                return Result("cancelled", "Tədbir ləğv edilib.", ticket);

            if (ticket.Status != EventTicketStatus.Paid)
                return Result("cancelled", "Bilet etibarsızdır (ödənilməyib və ya ləğv edilib).", ticket);

            if (ticket.CheckedInAt != null)
                return Result("used", "Bu bilet artıq istifadə olunub.", ticket);

            var now = DateTime.UtcNow;
            var rows = await _context.EventTickets
                .Where(t => t.Id == ticketId && t.Status == EventTicketStatus.Paid && t.CheckedInAt == null)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(t => t.CheckedInAt, now)
                    .SetProperty(t => t.CheckedInBy, adminName), ct);

            if (rows == 0)
            {
                var again = await _context.EventTickets.AsNoTracking().FirstAsync(t => t.Id == ticketId, ct);
                return Result("used", "Bu bilet artıq istifadə olunub.", again);
            }

            ticket.CheckedInAt = now;
            return Result("ok", "Giriş təsdiqləndi.", ticket);
        }

        public async Task<CheckInResultDto> UndoCheckInAsync(long eventId, long ticketId, CancellationToken ct)
        {
            var ticket = await _context.EventTickets.FirstOrDefaultAsync(t => t.Id == ticketId && t.EventId == eventId, ct)
                ?? throw new NotFoundException("Bilet tapılmadı.");

            ticket.CheckedInAt = null;
            ticket.CheckedInBy = null;
            ticket.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(ct);

            return Result("undone", "Giriş qeydi ləğv edildi.", ticket);
        }


        public async Task<EventRevenueDto> GetRevenueAsync(DateTime? from, DateTime? to, CancellationToken ct)
        {
            var query = _context.Events.AsNoTracking().Where(e => e.Status == EventStatus.Published);
            if (from.HasValue) query = query.Where(e => e.StartTime >= from.Value);
            if (to.HasValue) query = query.Where(e => e.StartTime <= to.Value);

            var events = await query.OrderByDescending(e => e.StartTime).ToListAsync(ct);
            var stats = await StatsAsync(events.Select(e => e.Id).ToList(), ct);

            var rows = new List<EventRevenueRowDto>();
            foreach (var e in events)
            {
                stats.TryGetValue(e.Id, out var st);
                if (st.Sold == 0) continue;

                var (our, org) = Split(e, st.Gross);
                rows.Add(new EventRevenueRowDto(
                    e.Id, e.Code, e.Title, e.StartTime, e.HallName, st.Sold, st.Gross, our, org,
                    e.OrganizerSharePercent, e.Status));
            }

            return new EventRevenueDto(
                rows, rows.Sum(r => r.Gross), rows.Sum(r => r.OurShare), rows.Sum(r => r.OrganizerShare), rows.Sum(r => r.TicketsSold));
        }


        private readonly record struct EventStat(int Sold, int Held, int CheckedIn, decimal Gross);

        private async Task<Dictionary<long, EventStat>> StatsAsync(List<long> eventIds, CancellationToken ct)
        {
            var result = new Dictionary<long, EventStat>();
            if (eventIds.Count == 0) return result;

            var tickets = await _context.EventTickets.AsNoTracking()
                .Where(t => eventIds.Contains(t.EventId)
                            && (t.Status == EventTicketStatus.Paid || t.Status == EventTicketStatus.Held))
                .Select(t => new { t.EventId, t.Status, t.Price, t.CheckedInAt })
                .ToListAsync(ct);

            foreach (var g in tickets.GroupBy(t => t.EventId))
            {
                var paid = g.Where(t => t.Status == EventTicketStatus.Paid).ToList();
                result[g.Key] = new EventStat(
                    paid.Count,
                    g.Count(t => t.Status == EventTicketStatus.Held),
                    paid.Count(t => t.CheckedInAt != null),
                    paid.Sum(t => t.Price));
            }

            return result;
        }

        private static decimal Round2(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

        private static (decimal Our, decimal Organizer) Split(Event e, decimal gross)
        {
            var our = Round2(gross * (100 - e.OrganizerSharePercent) / 100m);
            return (our, gross - our);
        }

        private async Task EnsureHallFreeAsync(long roomId, DateTime start, DateTime end, long? ignoreBookingId, CancellationToken ct)
        {
            var overlap = await _context.Bookings.AnyAsync(b =>
                b.RoomId == roomId
                && (ignoreBookingId == null || b.Id != ignoreBookingId.Value)
                && (b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.AwaitingPayment)
                && b.StartTime < end
                && b.EndTime > start, ct);

            if (overlap)
                throw new ConflictException("Bu zal seçilmiş vaxt aralığında artıq bron edilib.");
        }

        private static void ApplyStatus(Event ev, bool publish, bool hasSales)
        {
            if (publish) ev.Status = EventStatus.Published;
            else if (!hasSales) ev.Status = EventStatus.Draft;
        }

        private static string EventLabel(Event ev) => $"{ev.Code}: {ev.Title}";

        private record EventSnap(
            string Title, string Category, string? Description, string? ProgramText, string SpeakerName, string? SpeakerTitle,
            string? SpeakerBio, string OrganizerName, string? OrganizerContact, string HallName, DateTime Start, DateTime End,
            int Capacity, string RowCategories, decimal Vip, decimal Premium, decimal Standard, int Share, EventStatus Status)
        {
            public static EventSnap Take(Event e) => new(
                e.Title, e.Category, e.Description, e.ProgramText, e.SpeakerName, e.SpeakerTitle, e.SpeakerBio,
                e.OrganizerName, e.OrganizerContact, e.HallName, e.StartTime, e.EndTime, e.Capacity, e.RowCategories,
                e.VipPrice, e.PremiumPrice, e.StandardPrice, e.OrganizerSharePercent, e.Status);
        }

        // old == null: yeni tədbir, bütün əsas sahələr "yeni dəyər" kimi qeyd olunur.
        private static void Diff(AuditChangeList list, EventSnap? old, EventSnap now)
        {
            list.Diff("Başlıq", old?.Title, now.Title)
                .Diff("Kateqoriya", old?.Category, now.Category)
                .Diff("Zal", old?.HallName, now.HallName)
                .Diff("Başlama", old?.Start, now.Start)
                .Diff("Bitmə", old?.End, now.End)
                .Diff("Tutum", old?.Capacity, now.Capacity)
                .Diff("VIP qiymət", old?.Vip, now.Vip)
                .Diff("Premium qiymət", old?.Premium, now.Premium)
                .Diff("Standart qiymət", old?.Standard, now.Standard)
                .Diff("Təşkilatçı payı (%)", old?.Share, now.Share)
                .Diff("Natiq", old?.SpeakerName, now.SpeakerName)
                .Diff("Natiqin vəzifəsi", old?.SpeakerTitle, now.SpeakerTitle)
                .Diff("Təşkilatçı", old?.OrganizerName, now.OrganizerName)
                .Diff("Təşkilatçı əlaqə", old?.OrganizerContact, now.OrganizerContact)
                .Diff("Təsvir", old?.Description, now.Description)
                .Diff("Proqram", old?.ProgramText, now.ProgramText)
                .Diff("Natiq haqqında", old?.SpeakerBio, now.SpeakerBio)
                .Diff("Sıra kateqoriyaları", old?.RowCategories, now.RowCategories)
                .Diff("Status", old?.Status, now.Status);
        }

        private record EventData(
            string Title, string Category, string? Description, string? ProgramText, string SpeakerName, string? SpeakerTitle, string? SpeakerBio,
            string OrganizerName, string? OrganizerContact, DateTime StartTime, DateTime EndTime, int Capacity,
            string RowCategories, decimal VipPrice, decimal PremiumPrice, decimal StandardPrice, int OrganizerSharePercent);

        private static void ApplyText(Event ev, EventData d)
        {
            ev.Title = d.Title;
            ev.Category = d.Category;
            ev.Description = d.Description;
            ev.ProgramText = d.ProgramText;
            ev.SpeakerName = d.SpeakerName;
            ev.SpeakerTitle = d.SpeakerTitle;
            ev.SpeakerBio = d.SpeakerBio;
            ev.OrganizerName = d.OrganizerName;
            ev.OrganizerContact = d.OrganizerContact;
        }

        private static void Apply(Event ev, EventData d)
        {
            ApplyText(ev, d);
            ev.StartTime = d.StartTime;
            ev.EndTime = d.EndTime;
            ev.Capacity = d.Capacity;
            ev.RowCategories = d.RowCategories;
            ev.VipPrice = d.VipPrice;
            ev.PremiumPrice = d.PremiumPrice;
            ev.StandardPrice = d.StandardPrice;
            ev.OrganizerSharePercent = d.OrganizerSharePercent;
        }

        private static string? Clean(string? value, int maxLength, string fieldName)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            var v = value.Trim();
            if (v.Length > maxLength) throw new ArgumentException($"{fieldName} {maxLength} simvoldan uzun ola bilməz.");
            return v;
        }

        private static EventData Validate(SaveEventRequest r, RoomType roomType, int hallCapacity, bool isNew)
        {
            if (roomType != RoomType.ConferenceHall)
                throw new ArgumentException("Tədbirlər yalnız konfrans zalında keçirilə bilər.");

            var title = Clean(r.Title, 200, "Başlıq");
            if (title == null || title.Length < 3) throw new ArgumentException("Tədbir başlığını daxil edin (ən azı 3 simvol).");

            var category = (r.Category ?? string.Empty).Trim();
            if (!Categories.Contains(category)) throw new ArgumentException("Tədbir növünü siyahıdan seçin.");

            var speaker = Clean(r.SpeakerName, 150, "Natiqin adı");
            if (speaker == null) throw new ArgumentException("Natiqin adını daxil edin.");

            var organizer = Clean(r.OrganizerName, 200, "Təşkilatçı");
            if (organizer == null) throw new ArgumentException("Təşkilatçı şirkətin və ya şəxsin adını daxil edin.");

            if (r.EndTime <= r.StartTime) throw new ArgumentException("Bitmə vaxtı başlama vaxtından sonra olmalıdır.");
            if (r.EndTime - r.StartTime > TimeSpan.FromHours(24)) throw new ArgumentException("Tədbir 24 saatdan uzun ola bilməz.");
            if (isNew && r.StartTime <= BakuClock.Now) throw new ArgumentException("Başlama vaxtı gələcəkdə olmalıdır.");

            if (r.Capacity < SeatLayout.MinCapacity || r.Capacity > SeatLayout.MaxCapacity)
                throw new ArgumentException($"Yer sayı {SeatLayout.MinCapacity}–{SeatLayout.MaxCapacity} arasında olmalıdır.");
            if (r.Capacity > hallCapacity)
                throw new ArgumentException($"Yer sayı zalın tutumunu ({hallCapacity}) aşa bilməz.");

            var rowCount = SeatLayout.Rows(r.Capacity).Length;
            var rowCategories = string.IsNullOrWhiteSpace(r.RowCategories)
                ? SeatLayout.DefaultRowCategories(rowCount)
                : r.RowCategories.Trim().ToUpperInvariant();
            if (!SeatLayout.IsValidRowCategories(rowCategories, rowCount))
                throw new ArgumentException($"Sıra kateqoriyaları {rowCount} sıra üçün V, P, S hərflərindən ibarət olmalıdır.");

            if (r.OrganizerSharePercent is < 0 or > 100)
                throw new ArgumentException("Təşkilatçı payı 0–100 faiz arasında olmalıdır.");

            void CheckPrice(char key, decimal price, string name)
            {
                if (price < 0 || price > 100000)
                    throw new ArgumentException($"{name} qiyməti düzgün deyil.");
                if (rowCategories.Contains(key) && price <= 0)
                    throw new ArgumentException($"{name} sıraları var, bu kateqoriya üçün qiymət təyin edin.");
            }

            CheckPrice('V', r.VipPrice, "VIP");
            CheckPrice('P', r.PremiumPrice, "Premium");
            CheckPrice('S', r.StandardPrice, "Standart");

            return new EventData(
                title, category,
                Clean(r.Description, 4000, "Təsvir"),
                Clean(r.ProgramText, 2000, "Proqram"),
                speaker, Clean(r.SpeakerTitle, 200, "Natiqin vəzifəsi"),
                Clean(r.SpeakerBio, 1500, "Natiq haqqında"),
                organizer, Clean(r.OrganizerContact, 300, "Təşkilatçının əlaqəsi"),
                r.StartTime, r.EndTime, r.Capacity, rowCategories,
                Round2(r.VipPrice), Round2(r.PremiumPrice), Round2(r.StandardPrice), r.OrganizerSharePercent);
        }

        private static string? ExtractToken(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;

            var value = raw.Trim();

            var marker = "/Ticket/";
            var index = value.LastIndexOf(marker, StringComparison.OrdinalIgnoreCase);
            if (index >= 0) value = value[(index + marker.Length)..];

            var cut = value.IndexOfAny(new[] { '/', '?', '#' });
            if (cut >= 0) value = value[..cut];

            return value;
        }

        private static CheckInResultDto Result(string state, string message, EventTicket? t = null) => new(
            state, message, t?.Id, t?.TicketNo, t?.SeatLabel,
            t == null ? null : SeatLayout.CategoryName(t.Category), t?.HolderName, t?.CheckedInAt);
    }
}
