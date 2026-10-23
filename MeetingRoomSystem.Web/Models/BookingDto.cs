using MeetingRoomSystem.Web.Utilities.Enums;

namespace MeetingRoomSystem.Web.Models
{
    public record BookingDto(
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

    public record BookingExtensionDto(
        DateTime OriginalEndTime,
        decimal OriginalPrice,
        int Count,
        DateTime? LastExtendedAt);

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
        int? PlanMonths = null);
}