using MeetingRoomSystem.Web.Utilities.Enums;

namespace MeetingRoomSystem.Web.Utilities.Extensions
{
    public static class BookingStatusExtensions
    {
        public static string Label(this BookingStatus status) => status switch
        {
            BookingStatus.Confirmed => "Təsdiqlənib",
            BookingStatus.Pending => "Gözləyir",
            BookingStatus.Rejected => "Rədd edilib",
            _ => "Ləğv edilib",
        };

        public static string BadgeClass(this BookingStatus status) => status switch
        {
            BookingStatus.Confirmed => "text-bg-success",
            BookingStatus.Pending => "text-bg-warning",
            BookingStatus.Rejected => "text-bg-danger",
            _ => "text-bg-secondary",
        };
    }
}