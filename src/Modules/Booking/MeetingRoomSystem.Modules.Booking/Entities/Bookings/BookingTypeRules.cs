using MeetingRoomSystem.Modules.Rooms.Entities;

namespace MeetingRoomSystem.Modules.Booking.Entities
{
    public static class BookingTypeRules
    {
        public static bool IsAllowed(RoomType roomType, BookingType bookingType) => roomType switch
        {
            RoomType.ConferenceHall => bookingType == BookingType.Hourly,
            RoomType.MeetingRoom => true,
            RoomType.Office => bookingType == BookingType.Monthly,
            RoomType.Coworking => false,
            _ => false
        };

        public static void EnsureAllowed(RoomType roomType, BookingType bookingType)
        {
            if (IsAllowed(roomType, bookingType)) return;

            throw new ArgumentException(roomType switch
            {
                RoomType.ConferenceHall => "Konfrans zalı yalnız saatlıq bron edilə bilər.",
                RoomType.Office => "Ofis yalnız aylıq bron edilə bilər.",
                RoomType.Coworking => "Coworking bron edilmir, yalnız aylıq abunəlik kimi əldə edilir.",
                _ => "Bu otaq üçün seçilmiş bron növü mümkün deyil."
            });
        }
    }
}