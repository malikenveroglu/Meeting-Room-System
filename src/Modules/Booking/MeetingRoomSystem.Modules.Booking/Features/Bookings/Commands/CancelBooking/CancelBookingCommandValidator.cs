using FluentValidation;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CancelBooking
{
    public class CancelBookingCommandValidator : AbstractValidator<CancelBookingCommand>
    {
        public CancelBookingCommandValidator()
        {
            RuleFor(x => x.Id).GreaterThan(0);
        }
    }
}