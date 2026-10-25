using MediatR;
using Microsoft.Extensions.Logging;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Modules.Booking.Services;
using MeetingRoomSystem.Modules.Booking.Services.Payments;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CancelBooking
{
    public class CancelBookingHandler : IRequestHandler<CancelBookingCommand, CancelBookingResponse>
    {
        private readonly IBookingsDbContext _context;
        private readonly IBookingNotifier _notifier;
        private readonly IPaymentService _payments;
        private readonly ILogger<BusinessLog> _biz;

        public CancelBookingHandler(IBookingsDbContext context, IBookingNotifier notifier, IPaymentService payments, ILogger<BusinessLog> biz)
        {
            _biz = biz;
            _context = context;
            _notifier = notifier;
            _payments = payments;
        }

        public async Task<CancelBookingResponse> Handle(CancelBookingCommand request, CancellationToken cancellationToken)
        {
            var booking = await _context.Bookings.FirstOrDefaultAsync(b => b.Id == request.Id, cancellationToken);
            if (booking == null)
                throw new NotFoundException("Bron tapılmadı.");

            await _context.EnsureNotEventHallAsync(booking.Id, cancellationToken);

            if (booking.OrganiserId != request.CurrentUserId && !request.IsAdmin)
                throw new ForbiddenException("Yalnız təşkilatçı bronu ləğv edə bilər.");

            if (booking.Status is BookingStatus.Cancelled or BookingStatus.PaymentExpired)
                throw new ConflictException("Bron artıq ləğv edilib.");

            if (booking.Status == BookingStatus.Rejected)
                throw new ConflictException("Rədd edilmiş sorğu ləğv edilə bilməz.");

            var bakuNow = TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Asia/Baku"));

            if (booking.EndTime < bakuNow)
                throw new ConflictException("Bitmiş bron ləğv edilə bilməz.");

            if (!request.IsAdmin && booking.Status == BookingStatus.Confirmed && booking.StartTime <= bakuNow)
                throw new ForbiddenException("Başlamış bronu yalnız admin ləğv edə bilər.");

            var cancelledByAdmin = request.IsAdmin && booking.OrganiserId != request.CurrentUserId;
            if (cancelledByAdmin && string.IsNullOrWhiteSpace(request.Reason))
                throw new ArgumentException("Ləğv səbəbi tələb olunur.");

            var fullRefund = _payments.IsFullRefund(booking, request.IsAdmin);

            booking.Status = BookingStatus.Cancelled;
            booking.RejectionReason = cancelledByAdmin ? request.Reason!.Trim() : null;
            booking.PaymentDueAt = null;
            booking.UpdatedAt = DateTime.UtcNow;

            if (booking.ChangeStatus != null)
            {
                BookingChangeRules.Clear(booking);
                await _payments.CancelOpenPaymentsAsync(booking.Id, "Bron ləğv edildi.", cancellationToken);
            }

            var refund = await _payments.ProcessRefundAsync(booking, fullRefund, cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);

            _biz.LogInformation("Bron ləğv edildi: {Code}, icraçı {Role} {ActorId}, səbəb: {Reason}",
                booking.Code ?? booking.Id.ToString(), cancelledByAdmin ? "admin" : "təşkilatçı", request.CurrentUserId, booking.RejectionReason ?? "-");

            await _notifier.CancelledAsync(booking, cancelledByAdmin);
            await _notifier.PaymentRefundAsync(booking, refund);

            return new CancelBookingResponse(true);
        }
    }
}