using FluentValidation;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetRoomAvailability
{
    public class GetRoomAvailabilityQueryValidator : AbstractValidator<GetRoomAvailabilityQuery>
    {
        public const int MaxRangeDays = 400;

        public GetRoomAvailabilityQueryValidator()
        {
            RuleFor(x => x.RoomId).GreaterThan(0);

            RuleFor(x => x.To)
                .GreaterThan(x => x.From)
                .WithMessage("Bitmə tarixi başlanğıc tarixindən sonra olmalıdır.");

            RuleFor(x => x)
                .Must(x => (x.To - x.From).TotalDays <= MaxRangeDays)
                .When(x => x.To > x.From)
                .WithMessage($"Tarix aralığı maksimum {MaxRangeDays} gün ola bilər.")
                .WithName("To");
        }
    }
}