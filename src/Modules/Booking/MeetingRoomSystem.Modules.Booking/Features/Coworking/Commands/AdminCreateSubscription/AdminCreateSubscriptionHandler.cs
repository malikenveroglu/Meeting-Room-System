using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking;
using MeetingRoomSystem.Modules.Booking.Services;
using MeetingRoomSystem.Modules.Identity.Features.Users.Queries.GetUserById;
using MeetingRoomSystem.Modules.Rooms.Entities;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetRoomById;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Booking.Features.Coworking.Commands.AdminCreateSubscription
{
    public class AdminCreateSubscriptionHandler : IRequestHandler<AdminCreateSubscriptionCommand, BookingResponse>
    {
        private readonly IBookingsDbContext _context;
        private readonly IMediator _mediator;
        private readonly IBookingNotifier _notifier;

        public AdminCreateSubscriptionHandler(IBookingsDbContext context, IMediator mediator, IBookingNotifier notifier)
        {
            _context = context;
            _mediator = mediator;
            _notifier = notifier;
        }

        public async Task<BookingResponse> Handle(AdminCreateSubscriptionCommand request, CancellationToken cancellationToken)
        {
            var plan = CoworkingSubscriptions.Find(request.Months)
                ?? throw new ArgumentException("Abunəlik planı düzgün deyil. 1, 6 və ya 12 ay seçin.");

            var (methodText, provider) = (request.PaymentMethod ?? string.Empty).Trim().ToLowerInvariant() switch
            {
                "cash" => ("nağd", "Reception:Cash"),
                "card" => ("kartla", "Reception:Card"),
                _ => throw new ArgumentException("Ödəniş üsulunu seçin (nağd və ya kart)."),
            };

            var room = await _mediator.Send(new GetRoomByIdQuery(request.RoomId), cancellationToken);
            if (room.Type != RoomType.Coworking)
                throw new ArgumentException("Abunəlik yalnız coworking məkanı üçündür.");

            var user = await _mediator.Send(new GetUserByIdQuery(request.UserId), cancellationToken);
            var userName = $"{user.Name} {user.Surname}".Trim();
            if (userName.Length == 0) userName = user.Email;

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
                (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.AwaitingPayment) &&
                b.StartTime < end &&
                b.EndTime > start);

            if (await overlapping.AnyAsync(b => b.OrganiserId == user.Id, cancellationToken))
                throw new ConflictException(
                    "Bu müştərinin həmin müddətdə artıq abunəliyi (və ya təsdiq/ödəniş gözləyən sorğusu) var. Yeniləmək üçün abunəlik bitdikdən sonrakı tarixi seçin.");

            var holding = overlapping.Where(b => b.Status != BookingStatus.Pending && b.FrozenAt == null);
            if (await holding.CountAsync(cancellationToken) >= room.Capacity)
                throw new ConflictException("Seçilmiş dövr üçün coworking-də boş yer qalmayıb. Başqa tarix seçin.");

            var booking = new Entities.Booking
            {
                RoomId = room.Id,
                RoomName = room.Name,
                OrganiserId = user.Id,
                OrganiserName = userName,
                Title = CoworkingSubscriptions.BuildTitle(plan),
                StartTime = start,
                EndTime = end,
                Type = BookingType.Monthly,
                Status = BookingStatus.Confirmed,
                PaymentStatus = BookingPaymentStatus.Paid,
                TotalPrice = plan.Price,
                Note = $"Resepşendə ödənilib ({methodText}). Admin tərəfindən yaradılıb.",
            };

            await _context.AssignAsync(booking, room.Type, cancellationToken);
            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync(cancellationToken);

            _context.Payments.Add(new Payment
            {
                BookingId = booking.Id,
                UserId = booking.OrganiserId,
                Amount = plan.Price,
                Currency = "AZN",
                Provider = provider,
                Status = PaymentState.Paid,
                PaidAt = DateTime.UtcNow,
            });
            await _context.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);

            await _notifier.PaymentReceivedAsync(booking, plan.Price);

            return booking.ToResponse();
        }
    }
}
