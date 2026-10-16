using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking;
using MeetingRoomSystem.Modules.Booking.Services.Payments;
using MeetingRoomSystem.Modules.Rooms.Entities;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetRoomById;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Booking.Features.Coworking.Commands.SubscribeCoworking
{
    public class SubscribeCoworkingHandler : IRequestHandler<SubscribeCoworkingCommand, BookingResponse>
    {
        private readonly IBookingsDbContext _context;
        private readonly IMediator _mediator;
        private readonly IPaymentService _payments;

        public SubscribeCoworkingHandler(IBookingsDbContext context, IMediator mediator, IPaymentService payments)
        {
            _context = context;
            _mediator = mediator;
            _payments = payments;
        }

        public async Task<BookingResponse> Handle(SubscribeCoworkingCommand request, CancellationToken cancellationToken)
        {
            var plan = CoworkingSubscriptions.Find(request.Months)
                ?? throw new ArgumentException("Abunəlik planı düzgün deyil. 1, 6 və ya 12 ay seçin.");

            var room = await _mediator.Send(new GetRoomByIdQuery(request.RoomId), cancellationToken);
            if (room.Type != RoomType.Coworking)
                throw new ArgumentException("Abunəlik yalnız coworking məkanı üçündür.");

            var today = BakuClock.Now.Date;
            var start = request.StartDate.Date;
            if (start < today)
                throw new ArgumentException("Başlama tarixi keçmişdə ola bilməz.");
            if (start > today.AddDays(CoworkingSubscriptions.MaxStartOffsetDays))
                throw new ArgumentException($"Abunəliyə ən çox {CoworkingSubscriptions.MaxStartOffsetDays} gün irəli başlamaq olar.");

            var end = start.AddMonths(plan.Months);

            await using var tx = await _context.BeginAsync(room.Id, cancellationToken);

            var overlapping = _context.Bookings.Where(b =>
                b.RoomId == room.Id &&
                b.Type == BookingType.Monthly &&
                b.Title.StartsWith(CoworkingSubscriptions.TitlePrefix) &&
                (b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.AwaitingPayment) &&
                b.StartTime < end &&
                b.EndTime > start);

            if (await overlapping.AnyAsync(b => b.OrganiserId == request.UserId, cancellationToken))
                throw new ConflictException(
                    "Bu müddətdə artıq abunəliyiniz (və ya ödənişi gözlənilən abunəliyiniz) var. Yeniləmək üçün mövcud abunəlik bitdikdən sonrakı tarixi seçin.");

            if (await overlapping.CountAsync(cancellationToken) >= room.Capacity)
                throw new ConflictException("Seçilmiş dövr üçün coworking-də boş yer qalmayıb. Başqa tarix seçin.");

            var booking = new Entities.Booking
            {
                RoomId = room.Id,
                RoomName = room.Name,
                OrganiserId = request.UserId,
                OrganiserName = request.UserName,
                Title = CoworkingSubscriptions.BuildTitle(plan),
                StartTime = start,
                EndTime = end,
                Type = BookingType.Monthly,
                TotalPrice = plan.Price,
            };

            _payments.BeginHold(booking);

            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);

            return new BookingResponse(
                booking.Id, booking.RoomId, booking.RoomName, booking.OrganiserId, booking.OrganiserName,
                booking.Title, booking.StartTime, booking.EndTime, booking.Participants, booking.Status,
                booking.Type, booking.TotalPrice, CreatedAt: booking.CreatedAt, Note: booking.Note,
                PaymentStatus: booking.PaymentStatus, PaymentDueAt: booking.PaymentDueAt);
        }
    }
}
