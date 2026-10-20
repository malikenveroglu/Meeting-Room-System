using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Shared.Contracts;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Notifications
{
    public class RoomRenamedHandler : INotificationHandler<RoomRenamedNotification>
    {
        private readonly IBookingsDbContext _context;

        public RoomRenamedHandler(IBookingsDbContext context)
        {
            _context = context;
        }

        public async Task Handle(RoomRenamedNotification notification, CancellationToken cancellationToken)
        {
            var roomId = notification.RoomId;
            var name = notification.NewName;

            await _context.Bookings
                .Where(b => b.RoomId == roomId && b.RoomName != name)
                .ExecuteUpdateAsync(s => s.SetProperty(b => b.RoomName, name), cancellationToken);

            await _context.Bookings
                .Where(b => b.ChangeRoomId == roomId && b.ChangeRoomName != name)
                .ExecuteUpdateAsync(s => s.SetProperty(b => b.ChangeRoomName, name), cancellationToken);

            await _context.RoomReviews
                .Where(r => r.RoomId == roomId && r.RoomName != name)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.RoomName, name), cancellationToken);
        }
    }
}
