using MeetingRoomSystem.Web.Models;
using MeetingRoomSystem.Web.Utilities.Enums;

namespace MeetingRoomSystem.Web.Utilities.Extensions
{
    public static class RoomTypeExtensions
    {
        public static string Label(this RoomType type) => type switch
        {
            RoomType.ConferenceHall => "Konfrans zalı",
            RoomType.MeetingRoom => "Görüş otağı",
            RoomType.Office => "Ofis",
            RoomType.Coworking => "Coworking",
            _ => type.ToString()
        };

        public static bool AllowsBooking(this RoomType type, BookingType booking) => type switch
        {
            RoomType.ConferenceHall => booking == BookingType.Hourly,
            RoomType.MeetingRoom => true,
            RoomType.Office => booking == BookingType.Monthly,
            RoomType.Coworking => false,
            _ => false
        };

        public static string PriceLabel(this RoomDto room) => room.Type switch
        {
            RoomType.ConferenceHall => $"{room.PricePerHour:N2} ₼/saat",
            RoomType.Office => $"{room.PricePerMonth:N2} ₼/ay",
            RoomType.Coworking => $"{room.PricePerMonth:N2} ₼/ay (abunəlik)",
            _ => $"{room.PricePerHour:N2} ₼/saat · {room.PricePerMonth:N2} ₼/ay"
        };

        public static int TierFlag(this RoomTier tier) => 1 << ((int)tier - 1);

        public static int TierFlags(this IEnumerable<RoomTier> tiers)
            => tiers.Distinct().Aggregate(0, (acc, t) => acc | t.TierFlag());

        public static List<RoomTier> TiersFromFlags(int flags)
            => Enum.GetValues<RoomTier>().Where(t => (flags & t.TierFlag()) != 0).ToList();
        public static string DefaultsLabel(int typeFlags, int tierFlags)
        {
            var types = RoomTypesFromFlags(typeFlags);
            if (types.Count == 0) return "—";

            var tiers = TiersFromFlags(tierFlags);
            var tiersText = tiers.Count == 0 || tiers.Count == Enum.GetValues<RoomTier>().Length
                ? "bütün səviyyələr"
                : string.Join(", ", tiers);

            return $"{string.Join(", ", types.Select(t => t.Label()))} · {tiersText}";
        }
        public static int ToFlag(this RoomType type) => 1 << ((int)type - 1);

        public static int ToFlags(this IEnumerable<RoomType> types)
            => types.Distinct().Aggregate(0, (acc, t) => acc | t.ToFlag());

        public static List<RoomType> RoomTypesFromFlags(int flags)
            => Enum.GetValues<RoomType>().Where(t => (flags & t.ToFlag()) != 0).ToList();

        public static string FlagsLabel(int flags)
        {
            var types = RoomTypesFromFlags(flags);
            return types.Count == 0 ? "—" : string.Join(", ", types.Select(t => t.Label()));
        }
    }
}