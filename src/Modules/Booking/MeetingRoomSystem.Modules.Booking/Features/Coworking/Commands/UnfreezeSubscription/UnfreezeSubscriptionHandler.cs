using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking;
using MeetingRoomSystem.Modules.Booking.Services;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetRoomById;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Booking.Features.Coworking.Commands.UnfreezeSubscription
{
    public class UnfreezeSubscriptionHandler : IRequestHandler<UnfreezeSubscriptionCommand, BookingResponse>
    {
        private readonly IBookingsDbContext _context;
        private readonly IMediator _mediator;
        private readonly IBookingNotifier _notifier;

        public UnfreezeSubscriptionHandler(IBookingsDbContext context, IMediator mediator, IBookingNotifier notifier)
        {
            _context = context;
            _mediator = mediator;
            _notifier = notifier;
        }

        public async Task<BookingResponse> Handle(UnfreezeSubscriptionCommand request, CancellationToken cancellationToken)
        {
            var booking = await _context.Bookings.FirstOrDefaultAsync(b => b.Id == request.BookingId, cancellationToken)
                ?? throw new NotFoundException("Abunəlik tapılmadı.");

            if (!request.IsAdmin && booking.OrganiserId != request.UserId)
                throw new ForbiddenException("Bu abunəliyi aktiv etməyə icazəniz yoxdur.");

            if (!CoworkingSubscriptions.IsSubscription(booking))
                throw new ArgumentException("Bu bron coworking abunəliyi deyil.");

            if (booking.Status != BookingStatus.Confirmed || booking.FrozenAt == null)
                throw new ConflictException("Abunəlik dondurulmayıb.");

            var room = await _mediator.Send(new GetRoomByIdQuery(booking.RoomId), cancellationToken);

            var today = BakuClock.Now.Date;
            var remaining = booking.FrozenRemainingDays
                ?? Math.Max(1, (booking.EndTime.Date - booking.FrozenAt.Value.Date).Days);
            var newEnd = today.AddDays(remaining);

            await using var tx = await _context.BeginAsync(booking.RoomId, cancellationToken);

            var holding = await _context.Bookings.CountAsync(b =>
                b.Id != booking.Id &&
                b.RoomId == booking.RoomId &&
                b.Type == BookingType.Monthly &&
                b.Title.StartsWith(CoworkingSubscriptions.TitlePrefix) &&
                (b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.AwaitingPayment) &&
                b.FrozenAt == null &&
                b.StartTime < newEnd &&
                b.EndTime > today,
                cancellationToken);

            if (holding >= room.Capacity)
                throw new ConflictException("Hazırda coworking-də boş yer yoxdur. Yer boşalanda yenidən cəhd edin.");

            booking.EndTime = newEnd;
            booking.FrozenAt = null;
            booking.FrozenRemainingDays = null;
            booking.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);

            await _notifier.SubscriptionUnfrozenAsync(booking, request.IsAdmin);

            return booking.ToResponse();
        }
    }
}
