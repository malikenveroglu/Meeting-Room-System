namespace MeetingRoomSystem.Web.Utilities.Extensions
{
    public static class DateRangeExtensions
    {
        public static string ToEndOfDayParam(this DateTime date) =>
            date.Date.AddDays(1).AddSeconds(-1).ToString("yyyy-MM-ddTHH:mm:ss");
    }
}