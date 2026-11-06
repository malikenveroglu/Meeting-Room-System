using MediatR;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Modules.Rooms.Entities;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetBookingEditOptions
{
    public record GetBookingEditOptionsQuery(
        long BookingId,
        DateTime StartTime,
        DateTime EndTime,
        BookingType Type,
        int? ParticipantCount,
        string CurrentUserId,
        bool IsAdmin) : IRequest<BookingEditOptionsResponse>;

    public record BookingEditOptionsResponse(
        long BookingId,
        long CurrentRoomId,
        decimal CurrentPrice,
        List<BookingEditRoomOption> Rooms);

    public record BookingEditRoomOption(
        long RoomId,
        string RoomName,
        string FloorName,
        int Capacity,
        RoomType Type,
        decimal Price,
        decimal PriceDifference,
        bool IsCurrent);
}
