using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Commands.CreateRoom;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetAllRooms;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetAvailableRooms
{
    public class GetAvailableRoomsHandler : IRequestHandler<GetAvailableRoomsQuery, List<RoomResponse>>
    {
        private readonly IBookingsDbContext _context;
        private readonly IMediator _mediator;

        public GetAvailableRoomsHandler(IBookingsDbContext context, IMediator mediator)
        {
            _context = context;
            _mediator = mediator;
        }

        public async Task<List<RoomResponse>> Handle(GetAvailableRoomsQuery request, CancellationToken cancellationToken)
        {
            var candidateRooms = await _mediator.Send(new GetAllRoomsQuery(
                Search: null,
                MinCapacity: request.MinCapacity,
                MaxCapacity: null,
                FloorId: request.FloorId,
                EquipmentIds: request.EquipmentIds,
                Type: request.RoomType,
                SortBy: RoomSortBy.Name,
                Descending: false,
                Page: 1,
                PageSize: 1000), cancellationToken);

            var busyRoomIds = await _context.Bookings
                .Where(b => (b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.AwaitingPayment)
                         && b.StartTime < request.EndTime
                         && b.EndTime > request.StartTime)
                .Select(b => b.RoomId)
                .Distinct()
                .ToListAsync(cancellationToken);

            return candidateRooms.Items
                .Where(r => !busyRoomIds.Contains(r.Id)
                         && r.Type != MeetingRoomSystem.Modules.Rooms.Entities.RoomType.Coworking)
                .ToList();
        }
    }
}