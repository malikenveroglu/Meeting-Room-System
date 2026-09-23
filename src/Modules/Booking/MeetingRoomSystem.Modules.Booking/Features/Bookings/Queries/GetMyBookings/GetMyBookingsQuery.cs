using MediatR;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking;
using MeetingRoomSystem.Shared.Models;

namespace MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetMyBookings
{
    public record GetMyBookingsQuery(
        string CurrentUserId,
        bool UpcomingOnly = false,
        int Page = 1,
        int PageSize = 10) : IRequest<PagedResult<BookingResponse>>;
}