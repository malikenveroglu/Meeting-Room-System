using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Modules.Booking.Features.Reviews;
using MeetingRoomSystem.Modules.Booking.Services.Coworking;

namespace MeetingRoomSystem.Modules.Booking.Features.Coworking.Queries.VerifyCoworkingQr
{
    public class VerifyCoworkingQrHandler : IRequestHandler<VerifyCoworkingQrQuery, CoworkingVerifyResponse>
    {
        private static readonly CoworkingVerifyResponse Invalid = new("invalid", false, null, null, null, null);

        private readonly IBookingsDbContext _context;
        private readonly ICoworkingQrService _qr;

        public VerifyCoworkingQrHandler(IBookingsDbContext context, ICoworkingQrService qr)
        {
            _context = context;
            _qr = qr;
        }

        public async Task<CoworkingVerifyResponse> Handle(VerifyCoworkingQrQuery request, CancellationToken cancellationToken)
        {
            if (!_qr.TryReadToken(request.Token, out var bookingId))
                return Invalid;

            var booking = await _context.Bookings.AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == bookingId, cancellationToken);

            if (booking == null || !CoworkingSubscriptions.IsSubscription(booking))
                return Invalid;

            string state;
            if (booking.Status != BookingStatus.Confirmed || booking.PaymentStatus != BookingPaymentStatus.Paid)
            {
                state = "cancelled";
            }
            else if (booking.FrozenAt != null)
            {
                state = "frozen";
            }
            else
            {
                var now = BakuClock.Now;
                state = now < booking.StartTime ? "notStarted" : now >= booking.EndTime ? "expired" : "active";
            }

            return new CoworkingVerifyResponse(
                state,
                state == "active",
                ReviewNameMasker.Mask(booking.OrganiserName),
                booking.Title,
                booking.StartTime,
                booking.EndTime.AddDays(-1));
        }
    }
}
