using MeetingRoomSystem.Web.Utilities.Enums;

namespace MeetingRoomSystem.Web.Models
{
    public record BookingHistoryDto(
        DateTime At,
        BookingActorType ActorType,
        string? ActorName,
        string Action,
        string? Details);

    public record BookingLastChangeDto(
        BookingActorType Actor,
        string? ActorName,
        string Action,
        DateTime At);
}
