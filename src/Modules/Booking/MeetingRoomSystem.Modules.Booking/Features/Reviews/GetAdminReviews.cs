using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Shared.Models;

namespace MeetingRoomSystem.Modules.Booking.Features.Reviews
{
    public record AdminReviewResponse(
        long Id, long BookingId, long RoomId, string RoomName,
        string ReviewerName, int Rating, string? Comment, bool IsHidden, DateTime CreatedAt);

    public record GetAdminReviewsQuery(
        bool? Hidden = null, int? Rating = null, long? RoomId = null, int Page = 1, int PageSize = 15,
        string? Reviewer = null, string? Text = null)
        : IRequest<PagedResult<AdminReviewResponse>>;

    public class GetAdminReviewsHandler : IRequestHandler<GetAdminReviewsQuery, PagedResult<AdminReviewResponse>>
    {
        private readonly IBookingsDbContext _context;

        public GetAdminReviewsHandler(IBookingsDbContext context)
        {
            _context = context;
        }

        public async Task<PagedResult<AdminReviewResponse>> Handle(GetAdminReviewsQuery request, CancellationToken cancellationToken)
        {
            var page = request.Page < 1 ? 1 : request.Page;
            var pageSize = Math.Clamp(request.PageSize, 1, 100);

            var query = _context.RoomReviews.AsQueryable();

            if (request.Hidden.HasValue)
                query = query.Where(r => r.IsHidden == request.Hidden.Value);
            if (request.Rating is >= 1 and <= 5)
                query = query.Where(r => r.Rating == request.Rating.Value);
            if (request.RoomId.HasValue)
                query = query.Where(r => r.RoomId == request.RoomId.Value);

            if (!string.IsNullOrWhiteSpace(request.Reviewer))
            {
                var reviewer = request.Reviewer.Trim();
                query = query.Where(r => EF.Functions.Like(r.ReviewerName, $"%{reviewer}%"));
            }

            if (!string.IsNullOrWhiteSpace(request.Text))
            {
                var text = request.Text.Trim();
                query = query.Where(r => r.Comment != null && EF.Functions.Like(r.Comment, $"%{text}%"));
            }

            query = query.OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id);

            var total = await query.CountAsync(cancellationToken);

            var rows = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            var items = rows
                .Select(r => new AdminReviewResponse(
                    r.Id, r.BookingId, r.RoomId, r.RoomName,
                    r.ReviewerName, r.Rating, r.Comment, r.IsHidden, r.CreatedAt))
                .ToList();

            return new PagedResult<AdminReviewResponse>(items, page, pageSize, total);
        }
    }
}
