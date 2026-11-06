using BookingEntity = MeetingRoomSystem.Modules.Booking.Entities.Booking;

namespace MeetingRoomSystem.Modules.Booking.Services
{
    public static class BookingChangeRules
    {
        public static void Set(
            BookingEntity booking, long roomId, string roomName, DateTime start, DateTime end, decimal price, bool isExtension = false, int? planMonths = null)
        {
            booking.ChangeStatus = Entities.BookingChangeStatus.Requested;
            booking.ChangeRoomId = roomId;
            booking.ChangeRoomName = roomName;
            booking.ChangeStartTime = start;
            booking.ChangeEndTime = end;
            booking.ChangePrice = price;
            booking.ChangeRequestedAt = DateTime.UtcNow;
            booking.ChangeDueAt = null;
            booking.ChangeIsExtension = isExtension;
            booking.ChangePlanMonths = planMonths;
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
            booking.ChangeIsExtension = false;
            booking.ChangePlanMonths = null;
            booking.UpdatedAt = DateTime.UtcNow;
        }

        public static void RecordExtension(BookingEntity booking)
        {
            booking.OriginalEndTime ??= booking.EndTime;
            booking.OriginalTotalPrice ??= booking.TotalPrice;
            booking.ExtensionCount++;
            booking.LastExtendedAt = DateTime.UtcNow;
        }

        public static void Apply(BookingEntity booking, bool keepCurrentPrice)
        {
            if (booking.ChangeIsExtension)
                RecordExtension(booking);

            booking.RoomId = booking.ChangeRoomId ?? booking.RoomId;
            booking.RoomName = booking.ChangeRoomName ?? booking.RoomName;
            booking.StartTime = booking.ChangeStartTime ?? booking.StartTime;
            booking.EndTime = booking.ChangeEndTime ?? booking.EndTime;

            if (!keepCurrentPrice)
                booking.TotalPrice = booking.ChangePrice ?? booking.TotalPrice;

            if (booking.ChangePlanMonths is int months
                && Entities.CoworkingSubscriptions.IsSubscription(booking)
                && Entities.CoworkingSubscriptions.Find(months) is { } plan)
                booking.Title = Entities.CoworkingSubscriptions.BuildTitle(plan);

            Clear(booking);
        }
    }
}
