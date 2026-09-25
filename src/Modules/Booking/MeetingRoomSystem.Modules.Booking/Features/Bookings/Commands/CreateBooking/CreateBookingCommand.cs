using MediatR;
using MeetingRoomSystem.Modules.Booking.Entities;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking
{
    public record CreateBookingRequest(
        long RoomId,
        string Title,
        DateTime StartTime,
        DateTime EndTime,
        List<string>? Participants = null);

    public record CreateBookingCommand(
        long RoomId,
        string Title,
        DateTime StartTime,
        DateTime EndTime,
        string OrganiserId,
        string OrganiserName,
        List<string>? Participants = null) : IRequest<BookingResponse>;

    public record BookingResponse(
        long Id,
        long RoomId,
        string RoomName,
        string OrganiserId,
        string OrganiserName,
        string Title,
        DateTime StartTime,
        DateTime EndTime,
        List<string> Participants,
        BookingStatus Status);
}