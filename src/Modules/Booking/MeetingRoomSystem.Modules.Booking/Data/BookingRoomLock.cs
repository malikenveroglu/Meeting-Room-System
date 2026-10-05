using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace MeetingRoomSystem.Modules.Booking.Data
{
    public static class BookingRoomLock
    {
        public static async Task<IDbContextTransaction> BeginAsync(
            this IBookingsDbContext context, long roomId, CancellationToken cancellationToken)
        {
            var tx = await context.Database.BeginTransactionAsync(cancellationToken);

            var resource = $"room-booking-{roomId}";
            await context.Database.ExecuteSqlInterpolatedAsync($@"
                DECLARE @r int;
                EXEC @r = sp_getapplock
                    @Resource = {resource},
                    @LockMode = 'Exclusive',
                    @LockOwner = 'Transaction',
                    @LockTimeout = 10000;
                IF @r < 0 THROW 50001, 'Otaq üçün bron kilidi alına bilmədi, yenidən cəhd edin.', 1;",
                cancellationToken);

            return tx;
        }
    }
}