namespace MeetingRoomSystem.Modules.Rooms.Entities
{
    public static class RoomTierRates
    {
        public static (decimal PricePerHour, decimal PricePerMonth) GetRates(RoomTier tier) => tier switch
        {
            RoomTier.Standard => (5m, 800m),
            RoomTier.Premium => (10m, 1500m),
            RoomTier.VIP => (20m, 3000m),
            _ => throw new ArgumentOutOfRangeException(nameof(tier), tier, "Naməlum RoomTier dəyəri."),
        };
    }
}