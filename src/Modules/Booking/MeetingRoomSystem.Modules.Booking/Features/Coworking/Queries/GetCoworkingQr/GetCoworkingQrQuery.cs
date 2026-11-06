using MediatR;

namespace MeetingRoomSystem.Modules.Booking.Features.Coworking.Queries.GetCoworkingQr
{
    public record GetCoworkingQrQuery(long BookingId, string CurrentUserId, bool IsAdmin) : IRequest<CoworkingQrResponse>;

    public record CoworkingQrResponse(string Token, DateTime ValidFrom, DateTime ValidTo, bool IsActive);
}
