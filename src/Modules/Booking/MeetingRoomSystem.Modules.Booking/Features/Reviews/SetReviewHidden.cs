using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Booking.Features.Reviews
{
    public record SetReviewHiddenCommand(long Id, bool Hidden) : IRequest<bool>;

    public class SetReviewHiddenHandler : IRequestHandler<SetReviewHiddenCommand, bool>
    {
        private readonly IBookingsDbContext _context;

        public SetReviewHiddenHandler(IBookingsDbContext context)
        {
            _context = context;
        }

        public async Task<bool> Handle(SetReviewHiddenCommand request, CancellationToken cancellationToken)
        {
            var review = await _context.RoomReviews.FirstOrDefaultAsync(r => r.Id == request.Id, cancellationToken);
            if (review == null)
                throw new NotFoundException("Rəy tapılmadı.");

            review.IsHidden = request.Hidden;
            review.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}
