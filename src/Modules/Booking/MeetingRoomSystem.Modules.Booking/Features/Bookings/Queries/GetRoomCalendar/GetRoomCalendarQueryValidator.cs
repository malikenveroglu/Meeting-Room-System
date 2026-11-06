using FluentValidation;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetRoomCalendar
{
    public class GetRoomCalendarQueryValidator : AbstractValidator<GetRoomCalendarQuery>
    {
        public GetRoomCalendarQueryValidator()
        {
            RuleFor(x => x.RoomId).GreaterThan(0);

            RuleFor(x => x.To)
                .GreaterThan(x => x.From)
                .WithMessage("Bitmə tarixi başlanğıc tarixindən sonra olmalıdır.");
        }
    }
}