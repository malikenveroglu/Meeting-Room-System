using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking;
using MeetingRoomSystem.Modules.Booking.Services;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Booking.Features.Coworking.Commands.FreezeSubscription
{
    public class FreezeSubscriptionHandler : IRequestHandler<FreezeSubscriptionCommand, BookingResponse>
    {
        public const int MaxCustomerFreezes = 2;

        private readonly IBookingsDbContext _context;
        private readonly IBookingNotifier _notifier;

        public FreezeSubscriptionHandler(IBookingsDbContext context, IBookingNotifier notifier)
        {
            _context = context;
            _notifier = notifier;
        }

        public async Task<BookingResponse> Handle(FreezeSubscriptionCommand request, CancellationToken cancellationToken)
        {
            var booking = await _context.Bookings.FirstOrDefaultAsync(b => b.Id == request.BookingId, cancellationToken)
                ?? throw new NotFoundException("Abunəlik tapılmadı.");

            if (!request.IsAdmin && booking.OrganiserId != request.UserId)
                throw new ForbiddenException("Bu abunəliyi dondurmağa icazəniz yoxdur.");

            if (!CoworkingSubscriptions.IsSubscription(booking))
                throw new ArgumentException("Bu bron coworking abunəliyi deyil.");

            if (booking.Status != BookingStatus.Confirmed || booking.PaymentStatus != BookingPaymentStatus.Paid)
                throw new ConflictException("Yalnız aktiv (ödənilmiş) abunəlik dondurula bilər.");

            if (booking.FrozenAt != null)
                throw new ConflictException("Abunəlik artıq dondurulub.");

            var today = BakuClock.Now.Date;

            if (today < booking.StartTime.Date)
                throw new ConflictException("Abunəlik hələ başlamayıb. Başlamazdan əvvəl ləğv edə bilərsiniz.");

            var remaining = (booking.EndTime.Date - today).Days;
            if (remaining < 1)
                throw new ConflictException("Abunəliyin müddəti bitib.");

            if (!request.IsAdmin && booking.FreezeCount >= MaxCustomerFreezes)
                throw new ConflictException(
                    $"Abunəliyi ən çox {MaxCustomerFreezes} dəfə dondurmaq olar. Əlavə dondurma üçün administrasiya ilə əlaqə saxlayın.");

            await using var tx = await _context.BeginAsync(booking.RoomId, cancellationToken);

            booking.FrozenAt = BakuClock.Now;
            booking.FrozenRemainingDays = remaining;
            booking.FreezeCount += 1;
            booking.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);

            await _notifier.SubscriptionFrozenAsync(booking, request.IsAdmin);

            return booking.ToResponse();
        }
    }
}
