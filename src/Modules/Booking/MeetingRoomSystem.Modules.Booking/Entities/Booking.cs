namespace MeetingRoomSystem.Modules.Booking.Entities
{
    public class Booking : BaseAccountableEntity
    {
        public long RoomId { get; set; }
        public string RoomName { get; set; } = string.Empty;
        public string OrganiserId { get; set; } = string.Empty;
        public string OrganiserName { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public List<string> Participants { get; set; } = new();
        public BookingType Type { get; set; } = BookingType.Hourly;
        public decimal TotalPrice { get; set; }
        public BookingStatus Status { get; set; } = BookingStatus.Confirmed;
        public string? RejectionReason { get; set; }
        public BookingPaymentStatus PaymentStatus { get; set; } = BookingPaymentStatus.NotRequired;
        public DateTime? PaymentDueAt { get; set; }
        public string? Note { get; set; }
        public string? Code { get; set; }
        public int? CodeNumber { get; set; }
        public DateTime? FrozenAt { get; set; }
        public int? FrozenRemainingDays { get; set; }
        public int FreezeCount { get; set; }
        public BookingChangeStatus? ChangeStatus { get; set; }
        public long? ChangeRoomId { get; set; }
        public string? ChangeRoomName { get; set; }
        public DateTime? ChangeStartTime { get; set; }
        public DateTime? ChangeEndTime { get; set; }
        public decimal? ChangePrice { get; set; }
        public DateTime? ChangeRequestedAt { get; set; }
        public DateTime? ChangeDueAt { get; set; }
        public bool ChangeIsExtension { get; set; }
        public int? ChangePlanMonths { get; set; }
        public DateTime? OriginalEndTime { get; set; }
        public decimal? OriginalTotalPrice { get; set; }
        public int ExtensionCount { get; set; }
        public DateTime? LastExtendedAt { get; set; }
        public BookingActorType? LastActorType { get; set; }
        public string? LastActorName { get; set; }
        public string? LastAction { get; set; }
        public DateTime? LastChangedAt { get; set; }
    }
}