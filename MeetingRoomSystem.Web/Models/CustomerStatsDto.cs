namespace MeetingRoomSystem.Web.Models
{
    public record CustomerStatsDto(
        string OrganiserId,
        int TotalBookings,
        int ConfirmedCount,
        int CancelledCount,
        int UpcomingCount,
        decimal TotalSpent);

    public record CancelUpcomingResultDto(int CancelledCount);
}