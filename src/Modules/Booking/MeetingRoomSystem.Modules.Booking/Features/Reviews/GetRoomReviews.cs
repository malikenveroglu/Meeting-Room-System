using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Shared.Models;

namespace MeetingRoomSystem.Modules.Booking.Features.Reviews
{
    public record PublicReviewResponse(long Id, int Rating, string? Comment, string AuthorName, DateTime CreatedAt);

    public record GetRoomReviewsQuery(long RoomId, int Page = 1, int PageSize = 10)
        : IRequest<PagedResult<PublicReviewResponse>>;

    public class GetRoomReviewsHandler : IRequestHandler<GetRoomReviewsQuery, PagedResult<PublicReviewResponse>>
    {
        private readonly IBookingsDbContext _context;

        public GetRoomReviewsHandler(IBookingsDbContext context)
        {
            _context = context;
        }

        public async Task<PagedResult<PublicReviewResponse>> Handle(GetRoomReviewsQuery request, CancellationToken cancellationToken)
        {
            var page = request.Page < 1 ? 1 : request.Page;
            var pageSize = Math.Clamp(request.PageSize, 1, 50);

            var query = _context.RoomReviews
                .Where(r => r.RoomId == request.RoomId && !r.IsHidden)
                .OrderByDescending(r => r.CreatedAt)
                .ThenByDescending(r => r.Id);

            var total = await query.CountAsync(cancellationToken);

            var rows = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            var items = rows
                .Select(r => new PublicReviewResponse(
                    r.Id, r.Rating, r.Comment, ReviewNameMasker.Mask(r.ReviewerName), r.CreatedAt))
                .ToList();

            return new PagedResult<PublicReviewResponse>(items, page, pageSize, total);
        }
    }
}
