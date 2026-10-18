using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Modules.Booking.Services;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Booking.Features.Coworking.Commands.ResendSubscriptionQr
{
    public class ResendSubscriptionQrHandler : IRequestHandler<ResendSubscriptionQrCommand, Unit>
    {
        private readonly IBookingsDbContext _context;
        private readonly IBookingNotifier _notifier;

        public ResendSubscriptionQrHandler(IBookingsDbContext context, IBookingNotifier notifier)
        {
            _context = context;
            _notifier = notifier;
        }

        public async Task<Unit> Handle(ResendSubscriptionQrCommand request, CancellationToken cancellationToken)
        {
            var booking = await _context.Bookings.AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == request.BookingId, cancellationToken)
                ?? throw new NotFoundException("Abunəlik tapılmadı.");

            if (!CoworkingSubscriptions.IsSubscription(booking))
                throw new ArgumentException("Bu bron coworking abunəliyi deyil.");

            if (booking.Status != BookingStatus.Confirmed || booking.PaymentStatus != BookingPaymentStatus.Paid)
                throw new ConflictException("QR yalnız ödənilmiş, aktiv abunəlik üçün göndərilir.");

            if (booking.FrozenAt != null)
                throw new ConflictException("Abunəlik dondurulub, QR aktiv ediləndən sonra göndərilə bilər.");

            if (booking.EndTime <= BakuClock.Now)
                throw new ConflictException("Abunəliyin müddəti bitib.");

            if (!await _notifier.SubscriptionQrResendAsync(booking))
                throw new ConflictException("QR emaili göndərilə bilmədi (istifadəçinin e-poçtu tapılmadı və ya göndərmə xətası).");

            return Unit.Value;
        }
    }
}
