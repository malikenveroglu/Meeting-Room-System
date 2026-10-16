namespace MeetingRoomSystem.Modules.Booking.Services.Coworking
{
    public interface ICoworkingQrService
    {
        string CreateToken(long bookingId);

        bool TryReadToken(string? token, out long bookingId);
    }
}
