namespace MeetingRoomSystem.Web.Models
{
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
        string Status,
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
        string Status,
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
        string Status,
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

    public record AdminSaveEventRequest(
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

    public record EventCheckInResultDto(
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
        string Status);

    public record EventRevenueDto(
        List<EventRevenueRowDto> Items,
        decimal TotalGross,
        decimal TotalOurShare,
        decimal TotalOrganizerShare,
        int TotalTickets);
}
