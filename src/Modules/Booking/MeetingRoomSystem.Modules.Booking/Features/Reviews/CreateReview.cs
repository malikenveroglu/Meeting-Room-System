using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Data;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Shared.Exceptions;

namespace MeetingRoomSystem.Modules.Booking.Features.Reviews
{
    public record CreateReviewCommand(long BookingId, int Rating, string? Comment, string CurrentUserId)
        : IRequest<CreateReviewResponse>;

    public record CreateReviewResponse(long Id, long RoomId);

    public class CreateReviewCommandValidator : AbstractValidator<CreateReviewCommand>
    {
        public CreateReviewCommandValidator()
        {
            RuleFor(x => x.BookingId).GreaterThan(0);

            RuleFor(x => x.Rating)
                .InclusiveBetween(1, 5).WithMessage("Qiymət 1 ilə 5 arasında olmalıdır.");

            RuleFor(x => x.Comment)
                .MaximumLength(500).WithMessage("Rəy 500 simvoldan uzun ola bilməz.");
        }
    }

    public class CreateReviewHandler : IRequestHandler<CreateReviewCommand, CreateReviewResponse>
    {
        private readonly IBookingsDbContext _context;

        public CreateReviewHandler(IBookingsDbContext context)
        {
            _context = context;
        }

        public async Task<CreateReviewResponse> Handle(CreateReviewCommand request, CancellationToken cancellationToken)
        {
            var booking = await _context.Bookings.FirstOrDefaultAsync(b => b.Id == request.BookingId, cancellationToken);
            if (booking == null)
                throw new NotFoundException("Bron tapılmadı.");

            if (booking.OrganiserId != request.CurrentUserId)
                throw new ForbiddenException("Yalnız bronu edən istifadəçi rəy yaza bilər.");

            if (booking.Status != BookingStatus.Confirmed)
                throw new ConflictException("Rəy yalnız təsdiqlənmiş bron üçün yazıla bilər.");

            if (booking.EndTime > BakuClock.Now)
                throw new ConflictException("Rəyi bron bitəndən sonra yaza bilərsiniz.");

            var exists = await _context.RoomReviews.AnyAsync(r => r.BookingId == booking.Id, cancellationToken);
            if (exists)
                throw new ConflictException("Bu bron üçün artıq rəy yazılıb.");

            var comment = string.IsNullOrWhiteSpace(request.Comment) ? null : request.Comment.Trim();

            var review = new RoomReview
            {
                BookingId = booking.Id,
                RoomId = booking.RoomId,
                RoomName = booking.RoomName,
                ReviewerId = booking.OrganiserId,
                ReviewerName = booking.OrganiserName,
                Rating = request.Rating,
                Comment = comment,
            };

            _context.RoomReviews.Add(review);
            await _context.SaveChangesAsync(cancellationToken);

            return new CreateReviewResponse(review.Id, review.RoomId);
        }
    }
}
