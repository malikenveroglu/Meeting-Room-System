using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Booking.Entities;

namespace MeetingRoomSystem.Modules.Booking.Data
{
    public static class EventCodes
    {
        private const int FirstNumber = 100;

        public static string Format(int number) => $"E-{number}";

        public static async Task AssignAsync(this IBookingsDbContext context, Event ev, CancellationToken cancellationToken)
        {
            var resource = "event-code-number";
            await context.Database.ExecuteSqlInterpolatedAsync($@"
                DECLARE @r int;
                EXEC @r = sp_getapplock
                    @Resource = {resource},
                    @LockMode = 'Exclusive',
                    @LockOwner = 'Transaction',
                    @LockTimeout = 10000;
                IF @r < 0 THROW 50003, 'Tədbir kodu üçün kilid alına bilmədi, yenidən cəhd edin.', 1;",
                cancellationToken);

            var max = await context.Events.MaxAsync(e => (int?)e.CodeNumber, cancellationToken);
            var number = Math.Max(max ?? 0, FirstNumber - 1) + 1;
            ev.CodeNumber = number;
            ev.Code = Format(number);
        }

        public static string Compact(string code) => code.Replace("-", string.Empty);
    }
}
