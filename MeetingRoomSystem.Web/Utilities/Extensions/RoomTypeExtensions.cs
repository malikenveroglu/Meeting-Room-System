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
            _ => type.ToString()
        };

        public static bool AllowsBooking(this RoomType type, BookingType booking) => type switch
        {
            RoomType.ConferenceHall => booking == BookingType.Hourly,
            RoomType.MeetingRoom => true,
            RoomType.Office => booking == BookingType.Monthly,
            _ => false
        };

        public static string PriceLabel(this RoomDto room) => room.Type switch
        {
            RoomType.ConferenceHall => $"{room.PricePerHour:N2} ₼/saat",
            RoomType.Office => $"{room.PricePerMonth:N2} ₼/ay",
            _ => $"{room.PricePerHour:N2} ₼/saat · {room.PricePerMonth:N2} ₼/ay"
        };
    }
}