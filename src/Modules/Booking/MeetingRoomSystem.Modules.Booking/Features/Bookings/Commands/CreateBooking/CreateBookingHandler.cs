using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Modules.Booking.Services;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetRoomById;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking
{
    public class CreateBookingHandler : IRequestHandler<CreateBookingCommand, BookingResponse>
    {
        private readonly IBookingsDbContext _context;
        private readonly IMediator _mediator;
        private readonly IBookingNotifier _notifier;

        public CreateBookingHandler(IBookingsDbContext context, IMediator mediator, IBookingNotifier notifier)
        {
            _context = context;
            _mediator = mediator;
            _notifier = notifier;
        }

        public async Task<BookingResponse> Handle(CreateBookingCommand request, CancellationToken cancellationToken)
        {
            var room = await _mediator.Send(new GetRoomByIdQuery(request.RoomId), cancellationToken);

            BookingTypeRules.EnsureAllowed(room.Type, request.Type);

            if (request.Participants is { Count: > 0 } && request.Participants.Count > room.Capacity)
                throw new ArgumentException(
                    $"İştirakçıların sayı otağın tutumunu ({room.Capacity}) aşa bilməz.");

            await using var tx = await _context.BeginAsync(request.RoomId, cancellationToken);

            var hasOverlap = await _context.Bookings.AnyAsync(b =>
                b.RoomId == request.RoomId &&
                (b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.AwaitingPayment) &&
                b.StartTime < request.EndTime &&
                b.EndTime > request.StartTime,
                cancellationToken);

            if (hasOverlap)
                throw new ConflictException("Bu otaq seçilmiş vaxt aralığında artıq bron edilib.");

            var totalPrice = BookingPriceCalculator.Calculate(
                request.Type, request.StartTime, request.EndTime, room.PricePerHour, room.PricePerMonth);

            var booking = new Entities.Booking
            {
                RoomId = room.Id,
                RoomName = room.Name,
                OrganiserId = request.OrganiserId,
                OrganiserName = request.OrganiserName,
                Title = request.Title,
                StartTime = request.StartTime,
                EndTime = request.EndTime,
                Participants = request.Participants ?? new List<string>(),
                Status = request.AsAdmin ? BookingStatus.Confirmed : BookingStatus.Pending,
                Type = request.Type,
                TotalPrice = totalPrice,
                Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
            };

            await _context.AssignAsync(booking, room.Type, cancellationToken);
            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);

            if (booking.Status == BookingStatus.Pending)
                await _notifier.RequestCreatedAsync(booking);
            else
                await _notifier.CreatedByAdminAsync(booking);

            return new BookingResponse(
                booking.Id, booking.RoomId, booking.RoomName, booking.OrganiserId, booking.OrganiserName,
                booking.Title, booking.StartTime, booking.EndTime, booking.Participants, booking.Status,
                booking.Type, booking.TotalPrice, CreatedAt: booking.CreatedAt, Note: booking.Note,
                PaymentStatus: booking.PaymentStatus, PaymentDueAt: booking.PaymentDueAt, Code: booking.Code);
        }
    }
}