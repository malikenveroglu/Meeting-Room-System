using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Shared.Contracts;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Notifications
{
    public class UserRenamedHandler : INotificationHandler<UserRenamedNotification>
    {
        private readonly IBookingsDbContext _context;

        public UserRenamedHandler(IBookingsDbContext context)
        {
            _context = context;
        }

        public async Task Handle(UserRenamedNotification notification, CancellationToken cancellationToken)
        {
            var userId = notification.UserId;
            var oldName = notification.OldFullName;
            var newName = notification.NewFullName;

            if (string.IsNullOrWhiteSpace(oldName) || string.IsNullOrWhiteSpace(newName))
                return;

            await _context.Bookings
                .Where(b => b.OrganiserId == userId && b.OrganiserName == oldName)
                .ExecuteUpdateAsync(s => s.SetProperty(b => b.OrganiserName, newName), cancellationToken);

            await _context.RoomReviews
                .Where(r => r.ReviewerId == userId && r.ReviewerName == oldName)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.ReviewerName, newName), cancellationToken);
        }
    }
}
