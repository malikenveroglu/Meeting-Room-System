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
                var months = Math.Ceiling(duration.TotalDays / 30.0);
                return Math.Round(pricePerMonth * (decimal)months, 2);
            }

            var hours = (decimal)duration.TotalHours;
            return Math.Round(pricePerHour * hours, 2);
        }
    }
}