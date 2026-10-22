using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;

namespace MeetingRoomSystem.Modules.Booking.Features.Payments.Queries.GetMyPayments
{
    public class GetMyPaymentsHandler : IRequestHandler<GetMyPaymentsQuery, MyPaymentsResponse>
    {
        private readonly IBookingsDbContext _context;

        public GetMyPaymentsHandler(IBookingsDbContext context)
        {
            _context = context;
        }

        public async Task<MyPaymentsResponse> Handle(GetMyPaymentsQuery request, CancellationToken cancellationToken)
        {
            var query =
                from p in _context.Payments
                join b in _context.Bookings on p.BookingId equals b.Id
                where p.UserId == request.UserId && p.Status != PaymentState.Pending
                select new { Payment = p, Booking = b };

            if (request.Status.HasValue)
                query = query.Where(x => x.Payment.Status == request.Status.Value);

            var baku = TimeZoneInfo.FindSystemTimeZoneById("Asia/Baku");

            if (request.DateFrom.HasValue)
            {
                var fromUtc = TimeZoneInfo.ConvertTimeToUtc(
                    DateTime.SpecifyKind(request.DateFrom.Value.Date, DateTimeKind.Unspecified), baku);
                query = query.Where(x => x.Payment.CreatedAt >= fromUtc);
            }

            if (request.DateTo.HasValue)
            {
                var toUtc = TimeZoneInfo.ConvertTimeToUtc(
                    DateTime.SpecifyKind(request.DateTo.Value.Date.AddDays(1), DateTimeKind.Unspecified), baku);
                query = query.Where(x => x.Payment.CreatedAt < toUtc);
            }

            var page = request.Page < 1 ? 1 : request.Page;
            var pageSize = request.PageSize < 1 ? 10 : Math.Min(request.PageSize, 100);

            var totalCount = await query.CountAsync(cancellationToken);

            var totalPaid = await query
                .Where(x => x.Payment.Status == PaymentState.Paid)
                .SumAsync(x => (decimal?)(x.Payment.Amount - (x.Payment.RefundedAmount ?? 0m)), cancellationToken) ?? 0m;

            var totalRefunded = await query
                .Where(x => x.Payment.Status == PaymentState.Refunded || x.Payment.RefundedAmount > 0)
                .SumAsync(x => (decimal?)(x.Payment.RefundedAmount ?? x.Payment.Amount), cancellationToken) ?? 0m;

            var totalCharged = await query
                .Where(x => x.Payment.Status == PaymentState.Paid
                         || x.Payment.Status == PaymentState.Refunded
                         || x.Payment.Status == PaymentState.RefundFailed)
                .SumAsync(x => (decimal?)x.Payment.Amount, cancellationToken) ?? 0m;

            var operationCount = await query
                .CountAsync(x => x.Payment.Status == PaymentState.Paid
                              || x.Payment.Status == PaymentState.Refunded
                              || x.Payment.Status == PaymentState.RefundFailed, cancellationToken);

            var refundPending = await query
                .Where(x => x.Payment.Status == PaymentState.RefundFailed)
                .SumAsync(x => (decimal?)(x.Payment.Amount - (x.Payment.RefundedAmount ?? 0m)), cancellationToken) ?? 0m;

            var rows = await query
                .OrderByDescending(x => x.Payment.CreatedAt)
                .ThenByDescending(x => x.Payment.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            var items = rows.Select(x => new PaymentListItem(
                x.Payment.Id, x.Booking.Id, x.Booking.Title, x.Booking.RoomName,
                x.Booking.StartTime, x.Booking.EndTime,
                x.Payment.Amount, x.Payment.Currency, x.Payment.Status,
                x.Payment.CreatedAt, x.Payment.PaidAt, x.Payment.RefundedAt, x.Payment.RefundedAmount,
                x.Payment.FailureReason))
                .ToList();

            return new MyPaymentsResponse(items, page, pageSize, totalCount, totalPaid, totalRefunded, totalCharged, refundPending, operationCount);
        }
    }
}
