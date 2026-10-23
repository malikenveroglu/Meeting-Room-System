using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Rooms.Entities;
using BookingEntity = MeetingRoomSystem.Modules.Booking.Entities.Booking;

namespace MeetingRoomSystem.Modules.Booking.Data
{
    public static class BookingCodes
    {
        private const int FirstNumber = 100;

        public static char PrefixOf(RoomType type) => type switch
        {
            RoomType.MeetingRoom => 'M',
            RoomType.Office => 'O',
            RoomType.ConferenceHall => 'K',
            RoomType.Coworking => 'C',
            _ => 'M',
        };

        public static string Format(char prefix, int number) => $"{prefix}-{number}";

        public static async Task LockAsync(this IBookingsDbContext context, CancellationToken cancellationToken)
        {
            var resource = "booking-code-number";
            await context.Database.ExecuteSqlInterpolatedAsync($@"
                DECLARE @r int;
                EXEC @r = sp_getapplock
                    @Resource = {resource},
                    @LockMode = 'Exclusive',
                    @LockOwner = 'Transaction',
                    @LockTimeout = 10000;
                IF @r < 0 THROW 50002, 'Bron kodu üçün kilid alına bilmədi, yenidən cəhd edin.', 1;",
                cancellationToken);
        }

        public static async Task<int> NextNumberAsync(this IBookingsDbContext context, CancellationToken cancellationToken)
        {
            var max = await context.Bookings.MaxAsync(b => b.CodeNumber, cancellationToken);
            return Math.Max(max ?? 0, FirstNumber - 1) + 1;
        }

        /// <summary>Yeni bron üçün növbəti kodu təyin edir. Açıq tranzaksiya daxilində, SaveChanges-dən əvvəl çağırılır.</summary>
        public static async Task AssignAsync(
            this IBookingsDbContext context, BookingEntity booking, RoomType roomType, CancellationToken cancellationToken)
        {
            await context.LockAsync(cancellationToken);

            var number = await context.NextNumberAsync(cancellationToken);
            booking.CodeNumber = number;
            booking.Code = Format(PrefixOf(roomType), number);
        }
    }
}
