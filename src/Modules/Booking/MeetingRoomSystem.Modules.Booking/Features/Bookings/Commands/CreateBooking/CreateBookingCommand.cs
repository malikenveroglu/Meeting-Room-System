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
        int FreezeCount = 0,
        BookingChangeDto? PendingChange = null,
        BookingExtensionDto? Extension = null,
        BookingLastChangeDto? LastChange = null,
        string? Code = null);

    public record BookingLastChangeDto(
        BookingActorType Actor,
        string? ActorName,
        string Action,
        DateTime At)
    {
        public static BookingLastChangeDto? From(Entities.Booking b) =>
            b.LastChangedAt == null || b.LastActorType == null || string.IsNullOrEmpty(b.LastAction)
                ? null
                : new BookingLastChangeDto(b.LastActorType.Value, b.LastActorName, b.LastAction, b.LastChangedAt.Value);
    }

    public record BookingExtensionDto(
        DateTime OriginalEndTime,
        decimal OriginalPrice,
        int Count,
        DateTime? LastExtendedAt)
    {
        public static BookingExtensionDto? From(Entities.Booking b) =>
            b.ExtensionCount <= 0 || b.OriginalEndTime == null
                ? null
                : new BookingExtensionDto(
                    b.OriginalEndTime.Value,
                    b.OriginalTotalPrice ?? b.TotalPrice,
                    b.ExtensionCount,
                    b.LastExtendedAt);
    }

    public record BookingChangeDto(
        BookingChangeStatus Status,
        long RoomId,
        string RoomName,
        DateTime StartTime,
        DateTime EndTime,
        decimal NewPrice,
        decimal Difference,
        DateTime RequestedAt,
        DateTime? DueAt,
        bool IsExtension = false,
        int? PlanMonths = null)
    {
        public static BookingChangeDto? From(Entities.Booking b) =>
            b.ChangeStatus == null || b.ChangeStartTime == null || b.ChangeEndTime == null
                ? null
                : new BookingChangeDto(
                    b.ChangeStatus.Value,
                    b.ChangeRoomId ?? b.RoomId,
                    b.ChangeRoomName ?? b.RoomName,
                    b.ChangeStartTime.Value,
                    b.ChangeEndTime.Value,
                    b.ChangePrice ?? b.TotalPrice,
                    (b.ChangePrice ?? b.TotalPrice) - b.TotalPrice,
                    b.ChangeRequestedAt ?? b.CreatedAt,
                    b.ChangeDueAt,
                    b.ChangeIsExtension,
                    b.ChangePlanMonths);
    }
}