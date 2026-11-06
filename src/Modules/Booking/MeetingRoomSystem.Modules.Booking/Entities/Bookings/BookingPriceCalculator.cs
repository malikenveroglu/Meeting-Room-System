namespace MeetingRoomSystem.Modules.Booking.Entities
{
    public static class BookingPriceCalculator
    {
        public static decimal Calculate(
            BookingType type,
            DateTime startTime,
            DateTime endTime,
            decimal pricePerHour,
            decimal pricePerMonth)
        {
            var duration = endTime - startTime;

            if (type == BookingType.Monthly)
            {
                var days = (decimal)Math.Ceiling(duration.TotalDays);
                return Math.Round(pricePerMonth * days / 30m, 2);
            }

            var hours = (decimal)duration.TotalHours;
            return Math.Round(pricePerHour * hours, 2);
        }
    }
}