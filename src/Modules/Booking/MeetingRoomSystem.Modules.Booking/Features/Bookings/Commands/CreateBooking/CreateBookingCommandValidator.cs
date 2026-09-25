using FluentValidation;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking
{
    public class CreateBookingCommandValidator : AbstractValidator<CreateBookingCommand>
    {
        public CreateBookingCommandValidator()
        {
            RuleFor(x => x.RoomId).GreaterThan(0);

            RuleFor(x => x.Title)
                .NotEmpty().WithMessage("Bron başlığı tələb olunur.")
                .MaximumLength(200).WithMessage("Bron başlığı 200 simvoldan uzun ola bilməz.");

            RuleFor(x => x.StartTime)
                .GreaterThan(DateTime.UtcNow)
                .WithMessage("Başlanğıc vaxtı keçmişdə ola bilməz.");

            RuleFor(x => x.EndTime)
                .GreaterThan(x => x.StartTime)
                .WithMessage("Bitmə vaxtı başlanğıc vaxtından sonra olmalıdır.");

            RuleForEach(x => x.Participants)
                .NotEmpty().WithMessage("İştirakçı adı boş ola bilməz.")
                .MaximumLength(150).WithMessage("İştirakçı adı 150 simvoldan uzun ola bilməz.");
        }
    }
}