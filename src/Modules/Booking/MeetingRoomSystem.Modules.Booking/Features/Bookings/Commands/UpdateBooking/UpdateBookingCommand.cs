using MediatR;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.UpdateBooking
{
    public record UpdateBookingRequest(
        string Title,
        DateTime StartTime,
        DateTime EndTime,
        BookingType Type,
        List<string>? Participants = null,
        long? RoomId = null);

    public record UpdateBookingCommand(
        long Id,
        string Title,
        DateTime StartTime,
        DateTime EndTime,
        BookingType Type,
        string CurrentUserId,
        bool IsAdmin,
        List<string>? Participants = null,
        long? RoomId = null) : IRequest<BookingResponse>;
}