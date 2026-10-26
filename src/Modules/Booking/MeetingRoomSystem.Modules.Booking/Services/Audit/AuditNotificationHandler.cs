using MediatR;
using MeetingRoomSystem.Shared.Contracts;

namespace MeetingRoomSystem.Modules.Booking.Services.Audit
{
    public class AuditNotificationHandler : INotificationHandler<AuditNotification>
    {
        private readonly IAuditTrail _audit;

        public AuditNotificationHandler(IAuditTrail audit)
        {
            _audit = audit;
        }

        public Task Handle(AuditNotification notification, CancellationToken cancellationToken) =>
            _audit.RecordAsync(
                notification.EntityType, notification.EntityId, notification.EntityName,
                notification.Action, notification.Changes, cancellationToken, notification.EntityKey);
    }
}
