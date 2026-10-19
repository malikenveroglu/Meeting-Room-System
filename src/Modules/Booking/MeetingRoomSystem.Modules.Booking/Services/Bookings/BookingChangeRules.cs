using BookingEntity = MeetingRoomSystem.Modules.Booking.Entities.Booking;

namespace MeetingRoomSystem.Modules.Booking.Services
{
    public static class BookingChangeRules
    {
        public static void Set(
            BookingEntity booking, long roomId, string roomName, DateTime start, DateTime end, decimal price)
        {
            booking.ChangeStatus = Entities.BookingChangeStatus.Requested;
            booking.ChangeRoomId = roomId;
            booking.ChangeRoomName = roomName;
            booking.ChangeStartTime = start;
            booking.ChangeEndTime = end;
            booking.ChangePrice = price;
            booking.ChangeRequestedAt = DateTime.UtcNow;
            booking.ChangeDueAt = null;
            booking.UpdatedAt = DateTime.UtcNow;
        }

        public static void Clear(BookingEntity booking)
        {
            booking.ChangeStatus = null;
            booking.ChangeRoomId = null;
            booking.ChangeRoomName = null;
            booking.ChangeStartTime = null;
            booking.ChangeEndTime = null;
            booking.ChangePrice = null;
            booking.ChangeRequestedAt = null;
            booking.ChangeDueAt = null;
            booking.UpdatedAt = DateTime.UtcNow;
        }

        public static void Apply(BookingEntity booking, bool keepCurrentPrice)
        {
            booking.RoomId = booking.ChangeRoomId ?? booking.RoomId;
            booking.RoomName = booking.ChangeRoomName ?? booking.RoomName;
            booking.StartTime = booking.ChangeStartTime ?? booking.StartTime;
            booking.EndTime = booking.ChangeEndTime ?? booking.EndTime;

            if (!keepCurrentPrice)
                booking.TotalPrice = booking.ChangePrice ?? booking.TotalPrice;

            Clear(booking);
        }
    }
}
