namespace MeetingRoomSystem.Web.Models
{
    public record CustomerStatsDto(
        string OrganiserId,
        int TotalBookings,
        int ConfirmedCount,
        int CancelledCount,
        int UpcomingCount,
        decimal TotalSpent,
        int RejectedCount = 0);

    public record CancelUpcomingResultDto(int CancelledCount);
}