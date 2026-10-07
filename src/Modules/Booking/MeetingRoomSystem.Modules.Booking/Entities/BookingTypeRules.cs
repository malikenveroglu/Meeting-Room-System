using MeetingRoomSystem.Modules.Rooms.Entities;

namespace MeetingRoomSystem.Modules.Booking.Entities
{
    public static class BookingTypeRules
    {
        public static void EnsureAllowed(RoomType roomType, BookingType bookingType)
        {
            var allowed = roomType switch
            {
                RoomType.ConferenceHall => bookingType == BookingType.Hourly,
                RoomType.MeetingRoom => true,
                RoomType.Office => bookingType == BookingType.Monthly,
                _ => false
            };

            if (allowed) return;

            throw new ArgumentException(roomType switch
            {
                RoomType.ConferenceHall => "Konfrans zalı yalnız saatlıq bron edilə bilər.",
                RoomType.Office => "Ofis yalnız aylıq bron edilə bilər.",
                _ => "Bu otaq üçün seçilmiş bron növü mümkün deyil."
            });
        }
    }
}