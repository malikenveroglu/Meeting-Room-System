using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;

namespace MeetingRoomSystem.Modules.Booking.Features.Reviews
{
    /// <param name = "CanReview" > İstifadəçinin bu otaqda hələ rəy yazılmamış, bitmiş və təsdiqlənmiş bronu var.</param>
    /// <param name = "BookingId" > Rəy yazılacaq bron(CanReview = true olduqda).</param>
    /// <param name = "AlreadyReviewed" > Bitmiş bronları var, amma hamısı üçün rəy artıq yazılıb.</param>
    public record ReviewEligibilityResponse(bool CanReview, long? BookingId, bool AlreadyReviewed);

    public record GetReviewEligibilityQuery(long RoomId, string CurrentUserId) : IRequest<ReviewEligibilityResponse>;

    public class GetReviewEligibilityHandler : IRequestHandler<GetReviewEligibilityQuery, ReviewEligibilityResponse>
    {
        private readonly IBookingsDbContext _context;

        public GetReviewEligibilityHandler(IBookingsDbContext context)
        {
            _context = context;
        }

        public async Task<ReviewEligibilityResponse> Handle(GetReviewEligibilityQuery request, CancellationToken cancellationToken)
        {
            var now = BakuClock.Now;

            var endedIds = await _context.Bookings
                .Where(b => b.RoomId == request.RoomId
                         && b.OrganiserId == request.CurrentUserId
                         && b.Status == BookingStatus.Confirmed
                         && b.EndTime <= now)
                .OrderByDescending(b => b.EndTime)
                .Select(b => b.Id)
                .ToListAsync(cancellationToken);

            if (endedIds.Count == 0)
                return new ReviewEligibilityResponse(false, null, false);

            var reviewedIds = await _context.RoomReviews
                .Where(r => endedIds.Contains(r.BookingId))
                .Select(r => r.BookingId)
                .ToListAsync(cancellationToken);

            var free = endedIds.Where(id => !reviewedIds.Contains(id)).Select(id => (long?)id).FirstOrDefault();

            return free.HasValue
                ? new ReviewEligibilityResponse(true, free, false)
                : new ReviewEligibilityResponse(false, null, true);
        }
    }
}
