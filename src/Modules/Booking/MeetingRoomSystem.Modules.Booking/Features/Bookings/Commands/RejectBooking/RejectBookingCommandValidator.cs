using FluentValidation;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.RejectBooking
{
    public class RejectBookingCommandValidator : AbstractValidator<RejectBookingCommand>
    {
        public RejectBookingCommandValidator()
        {
            RuleFor(x => x.Id).GreaterThan(0);

            RuleFor(x => x.Reason)
                .NotEmpty().WithMessage("Rədd səbəbi tələb olunur.")
                .MaximumLength(500).WithMessage("Rədd səbəbi 500 simvoldan uzun ola bilməz.");
        }
    }
}