namespace MeetingRoomSystem.Shared.Models
{
    // Böyüyə bilən siyahılar üçün (Rooms, gələcəkdə Booking-in GetMyBookings/GetRoomCalendar-ı)
    // ortaq pagination cavab formatı — hər modul öz DTO-sunu List<T> yerinə bunun içinə qoyur.
    public record PagedResult<T>(
        List<T> Items,
        int Page,
        int PageSize,
        int TotalCount)
    {
        public int TotalPages => TotalCount == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
    }
}