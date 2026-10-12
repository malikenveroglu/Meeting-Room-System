using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;

namespace MeetingRoomSystem.Modules.Booking.Features.Reviews
{
    public record RoomRatingResponse(long RoomId, double Average, int Count);

    public record GetRoomRatingsQuery(List<long>? RoomIds = null, int? Top = null, int MinReviews = 1)
        : IRequest<List<RoomRatingResponse>>;

    public class GetRoomRatingsHandler : IRequestHandler<GetRoomRatingsQuery, List<RoomRatingResponse>>
    {
        private readonly IBookingsDbContext _context;

        public GetRoomRatingsHandler(IBookingsDbContext context)
        {
            _context = context;
        }

        public async Task<List<RoomRatingResponse>> Handle(GetRoomRatingsQuery request, CancellationToken cancellationToken)
        {
            var query = _context.RoomReviews.Where(r => !r.IsHidden);

            if (request.RoomIds is { Count: > 0 })
            {
                var ids = request.RoomIds;
                query = query.Where(r => ids.Contains(r.RoomId));
            }

            var grouped = await query
                .GroupBy(r => r.RoomId)
                .Select(g => new { RoomId = g.Key, Average = g.Average(x => (double)x.Rating), Count = g.Count() })
                .ToListAsync(cancellationToken);

            var minReviews = Math.Max(1, request.MinReviews);

            var ordered = grouped
                .Where(g => g.Count >= minReviews)
                .OrderByDescending(g => g.Average)
                .ThenByDescending(g => g.Count)
                .ThenBy(g => g.RoomId)
                .Select(g => new RoomRatingResponse(g.RoomId, Math.Round(g.Average, 1), g.Count));

            if (request.Top is > 0)
                ordered = ordered.Take(request.Top.Value);

            return ordered.ToList();
        }
    }
}
