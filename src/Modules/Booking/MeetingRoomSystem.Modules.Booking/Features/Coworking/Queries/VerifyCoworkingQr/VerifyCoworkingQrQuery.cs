using MediatR;

namespace MeetingRoomSystem.Modules.Booking.Features.Coworking.Queries.VerifyCoworkingQr
{
    public record CoworkingVerifyResponse(
        string State, bool Valid, string? Holder, string? Plan, DateTime? ValidFrom, DateTime? ValidTo);

    public record VerifyCoworkingQrQuery(string Token) : IRequest<CoworkingVerifyResponse>;
}
