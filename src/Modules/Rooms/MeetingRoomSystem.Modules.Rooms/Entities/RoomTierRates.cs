namespace MeetingRoomSystem.Modules.Rooms.Entities
{
    public static class RoomTierRates
    {
        public static (decimal PricePerHour, decimal PricePerMonth) GetRates(RoomType type, RoomTier tier)
        {
            var (hour, month) = type switch
            {
                RoomType.ConferenceHall => (200m, 0m),
                RoomType.MeetingRoom => (50m, 200m),
                RoomType.Office => (0m, 700m),
                _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Naməlum RoomType dəyəri."),
            };

            var multiplier = tier switch
            {
                RoomTier.Standard => 1m,
                RoomTier.Premium => 2m,
                RoomTier.VIP => 3m,
                _ => throw new ArgumentOutOfRangeException(nameof(tier), tier, "Naməlum RoomTier dəyəri."),
            };

            return (hour * multiplier, month * multiplier);
        }
    }
}