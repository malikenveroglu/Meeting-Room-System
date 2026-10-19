using MediatR;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking;
using MeetingRoomSystem.Shared.Models;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetAllBookings
{
    public record GetAllBookingsQuery(
        BookingStatus? Status = null,
        DateTime? DateFrom = null,
        DateTime? DateTo = null,
        long? RoomId = null,
        string? OrganiserId = null,
        string? Search = null,
        int Page = 1,
        int PageSize = 10,
        bool SortAscending = false,
        bool? HasChangeRequest = null) : IRequest<PagedResult<BookingResponse>>;
}