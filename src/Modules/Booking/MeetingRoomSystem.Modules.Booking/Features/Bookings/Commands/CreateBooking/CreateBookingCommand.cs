using MediatR;
using MeetingRoomSystem.Modules.Booking.Entities;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking
{
    public record CreateBookingRequest(
        long RoomId,
        string Title,
        DateTime StartTime,
        DateTime EndTime,
        BookingType Type,
        List<string>? Participants = null,
        string? OrganiserId = null,
        string? Note = null);

    public record CreateBookingCommand(
        long RoomId,
        string Title,
        DateTime StartTime,
        DateTime EndTime,
        BookingType Type,
        string OrganiserId,
        string OrganiserName,
        List<string>? Participants = null,
        bool AsAdmin = false,
        string? Note = null) : IRequest<BookingResponse>;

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
        BookingStatus Status,
        BookingType Type,
        decimal TotalPrice,
        string? RejectionReason = null,
        DateTime? CreatedAt = null,
        string? Note = null,
        BookingPaymentStatus? PaymentStatus = null,
        DateTime? PaymentDueAt = null,
        DateTime? FrozenAt = null,
        int? FrozenRemainingDays = null,
        int FreezeCount = 0);
}