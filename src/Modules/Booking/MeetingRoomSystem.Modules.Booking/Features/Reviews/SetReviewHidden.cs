using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Services.Audit;
using MeetingRoomSystem.Shared.Contracts;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Booking.Features.Reviews
{
    public record SetReviewHiddenCommand(long Id, bool Hidden) : IRequest<bool>;

    public class SetReviewHiddenHandler : IRequestHandler<SetReviewHiddenCommand, bool>
    {
        private readonly IBookingsDbContext _context;
        private readonly IAuditTrail _audit;

        public SetReviewHiddenHandler(IBookingsDbContext context, IAuditTrail audit)
        {
            _context = context;
            _audit = audit;
        }

        public async Task<bool> Handle(SetReviewHiddenCommand request, CancellationToken cancellationToken)
        {
            var review = await _context.RoomReviews.FirstOrDefaultAsync(r => r.Id == request.Id, cancellationToken);
            if (review == null)
                throw new NotFoundException("Rəy tapılmadı.");

            var changed = review.IsHidden != request.Hidden;
            review.IsHidden = request.Hidden;
            review.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);

            if (changed)
            {
                var changes = new AuditChangeList()
                    .Set("Qiymət", $"{review.Rating}/5")
                    .Set("Rəy", review.Comment);
                await _audit.RecordAsync(
                    AuditEntityTypes.Review, review.Id, $"{review.RoomName} · {review.ReviewerName}",
                    request.Hidden ? AuditActions.Hidden : AuditActions.Shown, changes.Items, cancellationToken);
            }

            return true;
        }
    }
}
