using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking;
using BookingEntity = MeetingRoomSystem.Modules.Booking.Entities.Booking;

namespace MeetingRoomSystem.Modules.Booking.Features.Coworking
{
    internal static class CoworkingResponseMapper
    {
        public static BookingResponse ToResponse(this BookingEntity b) => new(
            b.Id, b.RoomId, b.RoomName, b.OrganiserId, b.OrganiserName,
            b.Title, b.StartTime, b.EndTime, b.Participants, b.Status,
            b.Type, b.TotalPrice, b.RejectionReason, b.CreatedAt, b.Note,
            b.PaymentStatus, b.PaymentDueAt, b.FrozenAt, b.FrozenRemainingDays, b.FreezeCount, Code: b.Code);
    }
}
