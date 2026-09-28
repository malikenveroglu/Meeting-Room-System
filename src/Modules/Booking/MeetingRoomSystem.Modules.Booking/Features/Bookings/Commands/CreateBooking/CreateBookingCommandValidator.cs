using FluentValidation;
using MeetingRoomSystem.Modules.Booking.Entities;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking
{
    public class CreateBookingCommandValidator : AbstractValidator<CreateBookingCommand>
    {
        // Aylıq tarifin sərfəli istifadəsi üçün minimum müddət — bundan qısa bron üçün
        // "Monthly" seçmək məntiqsizdir (ucuz tarifdən sui-istifadəyə yol vermir).
        public const int MinMonthlyBookingDays = 28;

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

            RuleFor(x => x.Type)
                .IsInEnum().WithMessage("Bron tipi Hourly və ya Monthly olmalıdır.");

            RuleFor(x => x)
                .Must(x => (x.EndTime - x.StartTime).TotalDays >= MinMonthlyBookingDays)
                .When(x => x.Type == BookingType.Monthly)
                .WithMessage($"Aylıq (Monthly) tarif üçün bron müddəti minimum {MinMonthlyBookingDays} gün olmalıdır.")
                .WithName("Type");

            RuleForEach(x => x.Participants)
                .NotEmpty().WithMessage("İştirakçı adı boş ola bilməz.")
                .MaximumLength(150).WithMessage("İştirakçı adı 150 simvoldan uzun ola bilməz.");
        }
    }
}