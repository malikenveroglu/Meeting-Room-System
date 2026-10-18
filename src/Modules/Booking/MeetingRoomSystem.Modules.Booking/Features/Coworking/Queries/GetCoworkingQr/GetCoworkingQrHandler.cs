using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Modules.Booking.Services.Coworking;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Booking.Features.Coworking.Queries.GetCoworkingQr
{
    public class GetCoworkingQrHandler : IRequestHandler<GetCoworkingQrQuery, CoworkingQrResponse>
    {
        private readonly IBookingsDbContext _context;
        private readonly ICoworkingQrService _qr;

        public GetCoworkingQrHandler(IBookingsDbContext context, ICoworkingQrService qr)
        {
            _context = context;
            _qr = qr;
        }

        public async Task<CoworkingQrResponse> Handle(GetCoworkingQrQuery request, CancellationToken cancellationToken)
        {
            var booking = await _context.Bookings.AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == request.BookingId, cancellationToken)
                ?? throw new NotFoundException("Abunəlik tapılmadı.");

            if (booking.OrganiserId != request.CurrentUserId && !request.IsAdmin)
                throw new ForbiddenException("Bu abunəliyin QR kodunu görməyə icazəniz yoxdur.");

            if (!CoworkingSubscriptions.IsSubscription(booking))
                throw new ArgumentException("Bu bron coworking abunəliyi deyil.");

            if (booking.Status != BookingStatus.Confirmed || booking.PaymentStatus != BookingPaymentStatus.Paid)
                throw new ConflictException("QR kod yalnız ödənişdən sonra, aktiv abunəlik üçün verilir.");

            if (booking.FrozenAt != null)
                throw new ConflictException("Abunəlik dondurulub. QR kod aktiv etdikdən sonra yenidən işləyəcək.");

            var now = BakuClock.Now;
            return new CoworkingQrResponse(
                _qr.CreateToken(booking.Id),
                booking.StartTime,
                booking.EndTime.AddDays(-1),
                now >= booking.StartTime && now < booking.EndTime);
        }
    }
}
