namespace MeetingRoomSystem.Web.Models
{
    public record EventCardDto(
        long Id,
        string Code,
        string Title,
        string Category,
        string? ImageUrl,
        DateTime StartTime,
        DateTime EndTime,
        string HallName,
        string SpeakerName,
        string? SpeakerTitle,
        string OrganizerName,
        int Capacity,
        int SeatsLeft,
        bool IsPast,
        decimal? MinPrice);

    public record EventPriceDto(string Category, string Key, decimal? Price, int Free, int Total);

    public record EventDetailsDto(
        long Id,
        string Code,
        string Title,
        string Category,
        string? Description,
        string? ProgramText,
        string? ImageUrl,
        DateTime StartTime,
        DateTime EndTime,
        string HallName,
        string SpeakerName,
        string? SpeakerTitle,
        string? SpeakerBio,
        string OrganizerName,
        int Capacity,
        int SeatsLeft,
        bool IsPast,
        string Status,
        string? CancelReason,
        List<EventPriceDto> Prices,
        int HoldMinutes = 10);

    public record EventSeatMapDto(
        long EventId,
        string Code,
        string Title,
        string Category,
        DateTime StartTime,
        DateTime EndTime,
        string HallName,
        string SpeakerName,
        string? SpeakerTitle,
        int Capacity,
        int[] Rows,
        string RowCategories,
        decimal VipPrice,
        decimal PremiumPrice,
        decimal StandardPrice,
        List<string> TakenLabels,
        bool CanSell,
        string? CannotSellReason,
        int MaxPerOrder,
        int HoldMinutes = 10);

    public record EventTicketDto(
        long Id,
        long OrderId,
        long EventId,
        string EventCode,
        string EventTitle,
        string? EventImageUrl,
        DateTime StartTime,
        DateTime EndTime,
        string HallName,
        string SeatLabel,
        int RowIndex,
        int SeatNumber,
        string Category,
        decimal Price,
        string HolderName,
        string? TicketNo,
        string Status,
        DateTime? CheckedInAt,
        DateTime? PaidAt,
        string? PaymentReference,
        bool EventCancelled,
        bool EventPast,
        string Token);

    public record EventOrderDto(
        long Id,
        long EventId,
        string EventCode,
        string EventTitle,
        DateTime StartTime,
        string HallName,
        string Status,
        decimal Amount,
        string Currency,
        DateTime ExpiresAt,
        bool IsDemo,
        List<EventTicketDto> Tickets);

    public record EventOrderCompleteDto(long OrderId, string Status);

    public record EventTicketVerifyDto(
        string State,
        string? EventCode,
        string? EventTitle,
        DateTime? StartTime,
        string? HallName,
        string? SeatLabel,
        string? Category,
        string? TicketNo,
        DateTime? CheckedInAt);
}
