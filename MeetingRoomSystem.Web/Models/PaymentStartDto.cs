namespace MeetingRoomSystem.Web.Models
{
    public record PaymentStartDto(
        long PaymentId,
        long BookingId,
        decimal Amount,
        string Currency,
        string Provider,
        string? RedirectUrl,
        DateTime DueAt,
        bool IsDemo);

    public record PaymentCompleteDto(long PaymentId, long BookingId, string Status);
}
