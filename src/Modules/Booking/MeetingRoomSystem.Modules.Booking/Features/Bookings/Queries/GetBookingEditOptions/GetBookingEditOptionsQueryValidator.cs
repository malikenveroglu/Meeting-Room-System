using FluentValidation;
using MeetingRoomSystem.Modules.Booking.Entities;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetBookingEditOptions
{
    public class GetBookingEditOptionsQueryValidator : AbstractValidator<GetBookingEditOptionsQuery>
    {
        public GetBookingEditOptionsQueryValidator()
        {
            RuleFor(x => x.EndTime)
                .GreaterThan(x => x.StartTime)
                .WithMessage("Bitmə vaxtı başlanğıc vaxtından sonra olmalıdır.");

            RuleFor(x => x.Type)
                .IsInEnum().WithMessage("Bron tipi Hourly və ya Monthly olmalıdır.");
        }
    }
}
