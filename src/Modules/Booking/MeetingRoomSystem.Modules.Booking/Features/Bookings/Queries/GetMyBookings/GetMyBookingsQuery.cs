using MediatR;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking;
using MeetingRoomSystem.Shared.Models;
using MeetingRoomSystem.Modules.Booking.Entities;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetMyBookings
{
    public record GetMyBookingsQuery(
        string CurrentUserId,
        bool UpcomingOnly = false,
        int Page = 1,
        int PageSize = 10,
        BookingStatus? Status = null,
        DateTime? DateFrom = null,
        DateTime? DateTo = null,
        string? Search = null,
        bool SortAscending = false) : IRequest<PagedResult<BookingResponse>>;
}