using FluentValidation;
using MeetingRoomSystem.Modules.Booking.Entities;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking
{
    public class CreateBookingCommandValidator : AbstractValidator<CreateBookingCommand>
    {
        public const int MinMonthlyBookingDays = 28;
        public const int MaxHourlyBookingHours = 24;
        public const int MaxMonthlyBookingDays = 366;
        public const int MinHourlyBookingMinutes = 30;
        public const int MaxParticipants = 50;

        public CreateBookingCommandValidator()
        {
            RuleFor(x => x.RoomId).GreaterThan(0);

            RuleFor(x => x.Title)
                .NotEmpty().WithMessage("Bron başlığı tələb olunur.")
                .MaximumLength(200).WithMessage("Bron başlığı 200 simvoldan uzun ola bilməz.");

            RuleFor(x => x.StartTime)
                .Must(start => start > BakuClock.Now)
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

            RuleFor(x => x)
                .Must(x => (x.EndTime - x.StartTime).TotalHours <= MaxHourlyBookingHours)
                .When(x => x.Type == BookingType.Hourly)
                .WithMessage($"Saatlıq tarif üçün bron müddəti maksimum {MaxHourlyBookingHours} saat ola bilər.")
                .WithName("EndTime");

            RuleFor(x => x)
                .Must(x => (x.EndTime - x.StartTime).TotalDays <= MaxMonthlyBookingDays)
                .When(x => x.Type == BookingType.Monthly)
                .WithMessage($"Aylıq tarif üçün bron müddəti maksimum {MaxMonthlyBookingDays} gün ola bilər.")
                .WithName("EndTime");

            RuleFor(x => x)
                .Must(x => (x.EndTime - x.StartTime).TotalMinutes >= MinHourlyBookingMinutes)
                .When(x => x.Type == BookingType.Hourly && x.EndTime > x.StartTime)
                .WithMessage($"Saatlıq tarif üçün bron müddəti minimum {MinHourlyBookingMinutes} dəqiqə olmalıdır.")
                .WithName("EndTime");

            RuleFor(x => x.Participants)
                .Must(p => p == null || p.Count <= MaxParticipants)
                .WithMessage($"İştirakçıların sayı {MaxParticipants}-dən çox ola bilməz.");

            RuleForEach(x => x.Participants)
                .NotEmpty().WithMessage("İştirakçı adı boş ola bilməz.")
                .MaximumLength(150).WithMessage("İştirakçı adı 150 simvoldan uzun ola bilməz.");
        }
    }
}