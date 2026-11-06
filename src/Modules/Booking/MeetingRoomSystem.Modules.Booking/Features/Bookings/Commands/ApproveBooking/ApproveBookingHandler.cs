using MediatR;
using Microsoft.Extensions.Logging;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking;
using MeetingRoomSystem.Modules.Booking.Services;
using MeetingRoomSystem.Modules.Booking.Services.Payments;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetRoomById;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.ApproveBooking
{
    public class ApproveBookingHandler : IRequestHandler<ApproveBookingCommand, BookingResponse>
    {
        private readonly IBookingsDbContext _context;
        private readonly IMediator _mediator;
        private readonly IBookingNotifier _notifier;
        private readonly IPaymentService _payments;
        private readonly ILogger<BusinessLog> _biz;

        public ApproveBookingHandler(
            IBookingsDbContext context, IMediator mediator, IBookingNotifier notifier, IPaymentService payments, ILogger<BusinessLog> biz)
        {
            _biz = biz;
            _context = context;
            _mediator = mediator;
            _notifier = notifier;
            _payments = payments;
        }

        public async Task<BookingResponse> Handle(ApproveBookingCommand request, CancellationToken cancellationToken)
        {
            var booking = await _context.Bookings.FirstOrDefaultAsync(b => b.Id == request.Id, cancellationToken);
            if (booking == null)
                throw new NotFoundException("Bron tapılmadı.");

            await _context.EnsureNotEventHallAsync(booking.Id, cancellationToken);

            if (booking.Status != BookingStatus.Pending)
                throw new ConflictException("Yalnız gözləyən sorğu təsdiqlənə bilər.");

            if (booking.EndTime <= BakuClock.Now)
                throw new ConflictException("Sorğunun vaxtı keçib, təsdiqlənə bilməz.");

            var room = await _mediator.Send(new GetRoomByIdQuery(booking.RoomId), cancellationToken);

            await using var tx = await _context.BeginAsync(booking.RoomId, cancellationToken);

            var overlapping = _context.Bookings.Where(b =>
                b.Id != booking.Id &&
                b.RoomId == booking.RoomId &&
                (b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.AwaitingPayment) &&
                b.FrozenAt == null &&
                b.StartTime < booking.EndTime &&
                b.EndTime > booking.StartTime);


            var hasOverlap = CoworkingSubscriptions.IsSubscription(booking)
                ? await overlapping
                    .Where(b => b.Type == BookingType.Monthly && b.Title.StartsWith(CoworkingSubscriptions.TitlePrefix))
                    .CountAsync(cancellationToken) >= room.Capacity
                : await overlapping.AnyAsync(cancellationToken);

            if (hasOverlap)
                throw new ConflictException(
                    "Bu vaxt aralığında otaq artıq başqa təsdiqlənmiş bronla doludur. Sorğunu rədd edin.");

            var needsPayment = booking.TotalPrice > 0;
            if (needsPayment)
                _payments.BeginHold(booking);
            else
                booking.Status = BookingStatus.Confirmed;

            booking.RejectionReason = null;
            booking.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);

            _biz.LogInformation("Bron təsdiqləndi: {Code}, qiymət {Price} AZN, növbəti addım: {Next}",
                booking.Code ?? booking.Id.ToString(), booking.TotalPrice, needsPayment ? "ödəniş gözlənilir" : "təsdiqlənib");

            if (needsPayment)
                await _notifier.PaymentRequestedAsync(booking);
            else
                await _notifier.ApprovedAsync(booking);

            return new BookingResponse(
                booking.Id, booking.RoomId, booking.RoomName, booking.OrganiserId, booking.OrganiserName,
                booking.Title, booking.StartTime, booking.EndTime, booking.Participants, booking.Status,
                booking.Type, booking.TotalPrice, booking.RejectionReason, Note: booking.Note,
                PaymentStatus: booking.PaymentStatus, PaymentDueAt: booking.PaymentDueAt);
        }
    }
}