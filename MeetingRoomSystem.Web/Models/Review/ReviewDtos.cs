namespace MeetingRoomSystem.Web.Models
{
    public record RoomRatingDto(long RoomId, double Average, int Count);

    public record PublicReviewDto(long Id, int Rating, string? Comment, string AuthorName, DateTime CreatedAt);

    public record ReviewEligibilityDto(bool CanReview, long? BookingId, bool AlreadyReviewed);

    public record AdminReviewDto(
        long Id,
        long BookingId,
        long RoomId,
        string RoomName,
        string ReviewerName,
        int Rating,
        string? Comment,
        bool IsHidden,
        DateTime CreatedAt);
}
