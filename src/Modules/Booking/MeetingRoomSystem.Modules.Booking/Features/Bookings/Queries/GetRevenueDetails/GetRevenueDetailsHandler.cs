using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Modules.Booking.Services.Payments;
using BookingEntity = MeetingRoomSystem.Modules.Booking.Entities.Booking;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetRevenueDetails
{
    public class GetRevenueDetailsHandler : IRequestHandler<GetRevenueDetailsQuery, RevenueDetailsResponse>
    {
        private const int Limit = 500;

        private readonly IBookingsDbContext _context;
        private readonly IPaymentService _payments;

        public GetRevenueDetailsHandler(IBookingsDbContext context, IPaymentService payments)
        {
            _context = context;
            _payments = payments;
        }

        public async Task<RevenueDetailsResponse> Handle(GetRevenueDetailsQuery request, CancellationToken cancellationToken)
        {
            var query = _context.Bookings.ExcludeEventHalls(_context).AsNoTracking().AsQueryable();

            if (request.From.HasValue)
                query = query.Where(b => b.StartTime >= request.From.Value);

            if (request.To.HasValue)
                query = query.Where(b => b.StartTime <= request.To.Value);

            return request.Kind switch
            {
                RevenueDetailKind.Refunded => await RefundedAsync(query, cancellationToken),
                RevenueDetailKind.ChangeRefund => await ChangeRefundAsync(query, cancellationToken),
                _ => await SimpleAsync(request.Kind, query, cancellationToken),
            };
        }

        private static async Task<RevenueDetailsResponse> SimpleAsync(
            RevenueDetailKind kind, IQueryable<BookingEntity> query, CancellationToken ct)
        {
            query = kind switch
            {
                RevenueDetailKind.Revenue => query.WhereRevenue(),
                RevenueDetailKind.Confirmed => query.Where(b => b.Status == BookingStatus.Confirmed),
                RevenueDetailKind.Forfeited => query.Where(b =>
                    b.Status == BookingStatus.Cancelled && b.PaymentStatus == BookingPaymentStatus.Forfeited),
                RevenueDetailKind.RefundPending => query.Where(b => b.PaymentStatus == BookingPaymentStatus.RefundPending),
                RevenueDetailKind.Awaiting => query.Where(b => b.Status == BookingStatus.AwaitingPayment),
                _ => throw new ArgumentException("Naməlum kart növü."),
            };

            var totalCount = await query.CountAsync(ct);
            var totalAmount = await query.SumAsync(b => (decimal?)b.TotalPrice, ct) ?? 0m;

            var rows = await query
                .OrderByDescending(b => b.StartTime)
                .ThenByDescending(b => b.Id)
                .Take(Limit + 1)
                .ToListAsync(ct);

            var items = rows.Take(Limit)
                .Select(b => ToRow(b, b.TotalPrice, null, SimpleInfo(kind, b)))
                .ToList();

            return new RevenueDetailsResponse(kind, items, totalAmount, totalCount, rows.Count > Limit);
        }

        private async Task<RevenueDetailsResponse> RefundedAsync(IQueryable<BookingEntity> query, CancellationToken ct)
        {
            var ids = await query.Select(b => b.Id).ToListAsync(ct);

            var refunds = ids.Count == 0
                ? new Dictionary<long, (decimal Amount, DateTime? At)>()
                : (await _context.Payments
                    .AsNoTracking()
                    .Where(p => ids.Contains(p.BookingId) && p.RefundedAmount > 0)
                    .GroupBy(p => p.BookingId)
                    .Select(g => new { BookingId = g.Key, Amount = g.Sum(p => p.RefundedAmount ?? 0m), At = g.Max(p => p.RefundedAt) })
                    .ToListAsync(ct))
                    .ToDictionary(x => x.BookingId, x => (x.Amount, x.At));

            var refundedIds = refunds.Keys.ToList();

            var bookings = await query
                .Where(b => b.PaymentStatus == BookingPaymentStatus.Refunded || refundedIds.Contains(b.Id))
                .OrderByDescending(b => b.StartTime)
                .ThenByDescending(b => b.Id)
                .ToListAsync(ct);

            decimal AmountOf(BookingEntity b) => refunds.TryGetValue(b.Id, out var r) ? r.Amount : b.TotalPrice;

            var items = bookings.Take(Limit).Select(b =>
            {
                refunds.TryGetValue(b.Id, out var r);
                var info = b.Status == BookingStatus.Cancelled
                    ? "Ləğv edildi, məbləğ geri qaytarıldı"
                    : "Qismən geri ödəniş (vaxt/otaq dəyişikliyi və ya digər azalma)";
                return ToRow(b, AmountOf(b), r.At, info);
            }).ToList();

            return new RevenueDetailsResponse(
                RevenueDetailKind.Refunded, items, bookings.Sum(AmountOf), bookings.Count, bookings.Count > Limit);
        }

        private async Task<RevenueDetailsResponse> ChangeRefundAsync(IQueryable<BookingEntity> query, CancellationToken ct)
        {
            var candidates = await query
                .Where(b => b.ChangeStatus == BookingChangeStatus.Requested
                         && b.Status == BookingStatus.Confirmed
                         && b.PaymentStatus == BookingPaymentStatus.Paid
                         && b.ChangePrice != null
                         && b.ChangePrice < b.TotalPrice)
                .OrderByDescending(b => b.StartTime)
                .ThenByDescending(b => b.Id)
                .ToListAsync(ct);

            var bookings = candidates.Where(b => _payments.IsChangeDifferenceRefundable(b)).ToList();

            decimal AmountOf(BookingEntity b) => b.TotalPrice - (b.ChangePrice ?? b.TotalPrice);

            var items = bookings.Take(Limit).Select(b => ToRow(
                b, AmountOf(b), b.ChangeRequestedAt,
                $"İstənilən: {(b.ChangeStartTime ?? b.StartTime):dd.MM.yyyy HH:mm} – {(b.ChangeEndTime ?? b.EndTime):dd.MM.yyyy HH:mm}, {(b.ChangePrice ?? b.TotalPrice):0.##} ₼"))
                .ToList();

            return new RevenueDetailsResponse(
                RevenueDetailKind.ChangeRefund, items, bookings.Sum(AmountOf), bookings.Count, bookings.Count > Limit);
        }

        private static string? SimpleInfo(RevenueDetailKind kind, BookingEntity b) => kind switch
        {
            RevenueDetailKind.Revenue when b.Status == BookingStatus.Cancelled => "Gec ləğv (pul geri verilmir)",
            RevenueDetailKind.RefundPending => "Geri ödəniş icra olunmayıb, müştəriyə qaytarılmalıdır",
            RevenueDetailKind.Awaiting => "Ödəniş gözlənilir",
            _ => null,
        };

        private static RevenueDetailRow ToRow(BookingEntity b, decimal amount, DateTime? eventAt, string? info) =>
            new(b.Id, b.OrganiserName, b.Title, b.RoomName, b.Type, b.StartTime, b.EndTime,
                b.Status, b.PaymentStatus, b.TotalPrice, amount, eventAt, info, b.Code);
    }
}
