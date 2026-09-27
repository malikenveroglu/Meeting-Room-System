using FluentValidation;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetAvailableRooms
{
    public class GetAvailableRoomsQueryValidator : AbstractValidator<GetAvailableRoomsQuery>
    {
        public GetAvailableRoomsQueryValidator()
        {
            RuleFor(x => x.EndTime)
                .GreaterThan(x => x.StartTime)
                .WithMessage("Bitmə vaxtı başlanğıc vaxtından sonra olmalıdır.");
        }
    }
}