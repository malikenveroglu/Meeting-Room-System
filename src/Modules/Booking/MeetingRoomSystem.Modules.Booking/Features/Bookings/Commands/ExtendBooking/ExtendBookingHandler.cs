using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.ExtendBooking
{
    public class ExtendBookingHandler : IRequestHandler<ExtendBookingCommand, BookingResponse>
    {
        public const string TitlePrefix = "Uzatma: ";
        private const int MaxTitleLength = 200;

        private readonly IBookingsDbContext _context;
        private readonly IMediator _mediator;

        public ExtendBookingHandler(IBookingsDbContext context, IMediator mediator)
        {
            _context = context;
            _mediator = mediator;
        }

        public async Task<BookingResponse> Handle(ExtendBookingCommand request, CancellationToken cancellationToken)
        {
            var original = await _context.Bookings
                .AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == request.BookingId, cancellationToken)
                ?? throw new NotFoundException("Bron tapılmadı.");

            if (original.OrganiserId != request.UserId)
                throw new ForbiddenException("Bu bronu uzatmağa icazəniz yoxdur.");

            if (CoworkingSubscriptions.IsSubscription(original))
                throw new ArgumentException("Coworking abunəliyi bu yolla uzadılmır. Abunəliklərim bölməsində «Yenilə» düyməsindən istifadə edin.");

            if (original.Status != BookingStatus.Confirmed)
                throw new ConflictException("Yalnız təsdiqlənmiş (ödənilmiş) bron uzadıla bilər.");

            if (original.EndTime <= BakuClock.Now)
                throw new ConflictException("Bron artıq başa çatıb, uzatmaq olmur. Yeni bron yaradın.");

            if (request.NewEndTime <= original.EndTime)
                throw new ArgumentException("Yeni bitmə vaxtı cari bitmə vaxtından sonra olmalıdır.");

            var alreadyFollowed = await _context.Bookings.AnyAsync(b =>
                b.RoomId == original.RoomId &&
                b.OrganiserId == original.OrganiserId &&
                b.StartTime == original.EndTime &&
                (b.Status == BookingStatus.Pending
                    || b.Status == BookingStatus.AwaitingPayment
                    || b.Status == BookingStatus.Confirmed),
                cancellationToken);

            if (alreadyFollowed)
                throw new ConflictException("Bu bronun bitdiyi vaxtdan başlayan uzatma (və ya növbəti bron) artıq mövcuddur.");

            var baseTitle = original.Title.StartsWith(TitlePrefix, StringComparison.Ordinal)
                ? original.Title.Substring(TitlePrefix.Length)
                : original.Title;
            var title = TitlePrefix + baseTitle;
            if (title.Length > MaxTitleLength)
                title = title.Substring(0, MaxTitleLength);

            return await _mediator.Send(new CreateBookingCommand(
                original.RoomId,
                title,
                original.EndTime,
                request.NewEndTime,
                original.Type,
                request.UserId,
                request.UserName,
                original.Participants?.ToList(),
                false,
                original.Note), cancellationToken);
        }
    }
}
