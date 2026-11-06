using MediatR;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking;
using MeetingRoomSystem.Modules.Booking.Services;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetRoomById;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.ExtendBooking
{
    public class ExtendBookingHandler : IRequestHandler<ExtendBookingCommand, BookingResponse>
    {
        private readonly IBookingsDbContext _context;
        private readonly IMediator _mediator;
        private readonly IBookingNotifier _notifier;

        public ExtendBookingHandler(IBookingsDbContext context, IMediator mediator, IBookingNotifier notifier)
        {
            _context = context;
            _mediator = mediator;
            _notifier = notifier;
        }

        public async Task<BookingResponse> Handle(ExtendBookingCommand request, CancellationToken cancellationToken)
        {
            var booking = await _context.Bookings
                .FirstOrDefaultAsync(b => b.Id == request.BookingId, cancellationToken)
                ?? throw new NotFoundException("Bron tapılmadı.");

            await _context.EnsureNotEventHallAsync(booking.Id, cancellationToken);

            if (booking.OrganiserId != request.UserId)
                throw new ForbiddenException("Bu bronu uzatmağa icazəniz yoxdur.");

            if (CoworkingSubscriptions.IsSubscription(booking))
                throw new ArgumentException("Coworking abunəliyi bu yolla uzadılmır. Abunəliklərim bölməsində «Yenilə» düyməsindən istifadə edin.");

            if (booking.Status != BookingStatus.Confirmed)
                throw new ConflictException("Yalnız təsdiqlənmiş (ödənilmiş) bron uzadıla bilər.");

            if (booking.FrozenAt != null)
                throw new ConflictException("Dondurulmuş bron uzadıla bilməz.");

            if (booking.EndTime <= BakuClock.Now)
                throw new ConflictException("Bron artıq başa çatıb, uzatmaq olmur. Yeni bron yaradın.");

            if (booking.ChangeStatus != null)
                throw new ConflictException("Bu bron üçün gözləyən dəyişiklik/uzatma sorğusu var. Əvvəlcə onu tamamlayın və ya geri çəkin.");

            if (request.NewEndTime <= booking.EndTime)
                throw new ArgumentException("Yeni bitmə vaxtı cari bitmə vaxtından sonra olmalıdır.");

            var extra = request.NewEndTime - booking.EndTime;
            var total = request.NewEndTime - booking.StartTime;

            if (booking.Type == BookingType.Monthly)
            {
                if (extra.TotalDays < CreateBookingCommandValidator.MinMonthlyBookingDays)
                    throw new ArgumentException($"Ofis uzatması minimum {CreateBookingCommandValidator.MinMonthlyBookingDays} gün olmalıdır.");
                if (total.TotalDays > CreateBookingCommandValidator.MaxMonthlyBookingDays)
                    throw new ArgumentException($"Bronun ümumi müddəti maksimum {CreateBookingCommandValidator.MaxMonthlyBookingDays} gün ola bilər.");
            }
            else
            {
                if (extra.TotalMinutes < CreateBookingCommandValidator.MinHourlyBookingMinutes)
                    throw new ArgumentException($"Minimum uzatma müddəti {CreateBookingCommandValidator.MinHourlyBookingMinutes} dəqiqədir.");
                if (total.TotalHours > CreateBookingCommandValidator.MaxHourlyBookingHours)
                    throw new ArgumentException($"Saatlıq bronun ümumi müddəti maksimum {CreateBookingCommandValidator.MaxHourlyBookingHours} saat ola bilər.");
            }

            var room = await _mediator.Send(new GetRoomByIdQuery(booking.RoomId), cancellationToken);
            var newPrice = BookingPriceCalculator.Calculate(
                booking.Type, booking.StartTime, request.NewEndTime, room.PricePerHour, room.PricePerMonth);

            await using var tx = await _context.BeginAsync(booking.RoomId, cancellationToken);

            var oldEnd = booking.EndTime;
            var taken = await _context.Bookings.AnyAsync(b =>
                b.Id != booking.Id &&
                b.RoomId == booking.RoomId &&
                (b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.AwaitingPayment) &&
                b.FrozenAt == null &&
                b.StartTime < request.NewEndTime &&
                b.EndTime > oldEnd,
                cancellationToken);

            if (taken)
                throw new ConflictException("Uzatmaq istədiyiniz vaxt aralığı başqa bron tərəfindən tutulub.");

            var previous = BookingSnapshot.From(booking);

            if (booking.PaymentStatus == BookingPaymentStatus.Paid && newPrice > booking.TotalPrice)
            {
                BookingChangeRules.Set(
                    booking, booking.RoomId, booking.RoomName, booking.StartTime, request.NewEndTime, newPrice, isExtension: true);

                await _context.SaveChangesAsync(cancellationToken);
                await tx.CommitAsync(cancellationToken);

                await _notifier.ChangeRequestedAsync(booking);
                return ToResponse(booking);
            }

            BookingChangeRules.RecordExtension(booking);
            booking.EndTime = request.NewEndTime;
            booking.TotalPrice = newPrice;
            booking.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);

            await _notifier.UpdatedAsync(booking, previous, false, false, false);
            await _notifier.CustomerActionAsync(booking, "Müştəri bronu uzatdı",
                $"Bitmə vaxtı {oldEnd:dd.MM.yyyy HH:mm} → {booking.EndTime:dd.MM.yyyy HH:mm}.", previous);
            return ToResponse(booking);
        }

        private static BookingResponse ToResponse(Entities.Booking booking) => new(
            booking.Id, booking.RoomId, booking.RoomName, booking.OrganiserId, booking.OrganiserName,
            booking.Title, booking.StartTime, booking.EndTime, booking.Participants, booking.Status,
            booking.Type, booking.TotalPrice, Note: booking.Note, PaymentStatus: booking.PaymentStatus,
            PaymentDueAt: booking.PaymentDueAt, CreatedAt: booking.CreatedAt,
            FrozenAt: booking.FrozenAt, FrozenRemainingDays: booking.FrozenRemainingDays,
            FreezeCount: booking.FreezeCount, PendingChange: BookingChangeDto.From(booking),
            Extension: BookingExtensionDto.From(booking));
    }
}
