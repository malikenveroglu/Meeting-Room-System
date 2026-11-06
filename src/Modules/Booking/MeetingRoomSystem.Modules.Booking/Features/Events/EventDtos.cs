using MeetingRoomSystem.Modules.Booking.Entities;

namespace MeetingRoomSystem.Modules.Booking.Features.Events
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
        EventStatus Status,
        string? CancelReason,
        List<EventPriceDto> Prices,
        int HoldMinutes);

    public record SeatMapDto(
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
        int HoldMinutes);

    public record SeatRequest(string Seat, string HolderName);

    public record CreateEventOrderRequest(List<SeatRequest> Seats);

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
        EventTicketStatus Status,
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
        EventOrderStatus Status,
        decimal Amount,
        string Currency,
        DateTime ExpiresAt,
        bool IsDemo,
        List<EventTicketDto> Tickets);

    public record EventOrderCompleteDto(long OrderId, EventOrderStatus Status);

    public record TicketVerifyDto(
        string State,
        string? EventCode,
        string? EventTitle,
        DateTime? StartTime,
        string? HallName,
        string? SeatLabel,
        string? Category,
        string? TicketNo,
        DateTime? CheckedInAt);

    // ---------- Admin tərəf ----------

    public record AdminEventListItemDto(
        long Id,
        string Code,
        string Title,
        string Category,
        DateTime StartTime,
        DateTime EndTime,
        string HallName,
        long RoomId,
        int Capacity,
        int Sold,
        int Held,
        int CheckedIn,
        decimal Gross,
        decimal OurShare,
        decimal OrganizerShare,
        EventStatus Status,
        bool IsPast);

    public record AdminEventListDto(
        List<AdminEventListItemDto> Items,
        int TotalCount,
        int Page,
        int PageSize,
        decimal TotalGross,
        decimal TotalOurShare);

    public record EventAttendeeDto(
        long TicketId,
        string? TicketNo,
        string SeatLabel,
        string Category,
        string HolderName,
        string BuyerName,
        string? BuyerEmail,
        decimal Price,
        EventTicketStatus Status,
        DateTime? CheckedInAt,
        long OrderId,
        DateTime? PaidAt);

    public record AdminEventCategoryStatDto(string Category, string Key, decimal Price, int Total, int Sold, decimal Gross);

    public record AdminEventDetailsDto(
        long Id,
        string Code,
        string Title,
        string Category,
        string? Description,
        string? ProgramText,
        string SpeakerName,
        string? SpeakerTitle,
        string? SpeakerBio,
        string OrganizerName,
        string? OrganizerContact,
        string? ImageUrl,
        long RoomId,
        string HallName,
        long? HallBookingId,
        DateTime StartTime,
        DateTime EndTime,
        int Capacity,
        int[] Rows,
        string RowCategories,
        decimal VipPrice,
        decimal PremiumPrice,
        decimal StandardPrice,
        int OrganizerSharePercent,
        EventStatus Status,
        string? CancelReason,
        bool IsPast,
        int Sold,
        int Held,
        int CheckedIn,
        decimal Gross,
        decimal OurShare,
        decimal OrganizerShare,
        bool HasSales,
        List<AdminEventCategoryStatDto> Categories,
        List<EventAttendeeDto> Attendees,
        List<string> TakenLabels);

    public record SaveEventRequest(
        string Title,
        string Category,
        string? Description,
        string? ProgramText,
        string SpeakerName,
        string? SpeakerTitle,
        string? SpeakerBio,
        string OrganizerName,
        string? OrganizerContact,
        long RoomId,
        DateTime StartTime,
        DateTime EndTime,
        int Capacity,
        string RowCategories,
        decimal VipPrice,
        decimal PremiumPrice,
        decimal StandardPrice,
        int OrganizerSharePercent,
        bool Publish);

    public record CancelEventRequest(string? Reason);

    public record CheckInRequest(string? Token, long? TicketId);

    public record CheckInResultDto(
        string State,
        string Message,
        long? TicketId,
        string? TicketNo,
        string? SeatLabel,
        string? Category,
        string? HolderName,
        DateTime? CheckedInAt);

    public record EventRevenueRowDto(
        long EventId,
        string Code,
        string Title,
        DateTime StartTime,
        string HallName,
        int TicketsSold,
        decimal Gross,
        decimal OurShare,
        decimal OrganizerShare,
        int OrganizerSharePercent,
        EventStatus Status);

    public record EventRevenueDto(
        List<EventRevenueRowDto> Items,
        decimal TotalGross,
        decimal TotalOurShare,
        decimal TotalOrganizerShare,
        int TotalTickets);
}
