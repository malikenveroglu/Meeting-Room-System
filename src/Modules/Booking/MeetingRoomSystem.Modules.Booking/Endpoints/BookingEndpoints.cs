using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.AspNetCore.Routing;
using System.Security.Claims;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.UpdateBooking;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CancelBooking;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetAvailableRooms;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetRoomCalendar;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetMyBookings;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetBookingsByDate;

namespace MeetingRoomSystem.Modules.Booking.Endpoints
{
    public static class BookingEndpoints
    {
        public static void MapBookingEndpoints(this WebApplication app)
        {
            var group = app.MapGroup("/api/bookings").WithTags("Bookings");

            group.MapPost("/", CreateBooking).RequireAuthorization();
            group.MapPut("/{id}", UpdateBooking).RequireAuthorization();
            group.MapDelete("/{id}", CancelBooking).RequireAuthorization();

            group.MapGet("/available", GetAvailableRooms)
                .RequireAuthorization()
                .WithOpenApi(operation =>
                {
                    operation.Parameters[0].Description = "Axtarılan aralığın başlanğıcı (UTC)";
                    operation.Parameters[1].Description = "Axtarılan aralığın sonu (UTC)";
                    operation.Parameters[2].Description = "Minimum tutum";
                    operation.Parameters[3].Description = "Mərtəbənin ID-si";
                    operation.Parameters[4].Description = "Otaqda olmalı avadanlıqların ID-ləri — hamısı eyni anda olmalıdır";
                    return operation;
                });

            group.MapGet("/rooms/{roomId}/calendar", GetRoomCalendar)
                .RequireAuthorization()
                .WithOpenApi(operation =>
                {
                    operation.Parameters[1].Description = "Aralığın başlanğıcı (UTC)";
                    operation.Parameters[2].Description = "Aralığın sonu (UTC)";
                    return operation;
                });

            group.MapGet("/my", GetMyBookings)
                .RequireAuthorization()
                .WithOpenApi(operation =>
                {
                    operation.Parameters[0].Description = "true = yalnız gələcək bronlar, false = hamısı (default)";
                    operation.Parameters[1].Description = "Səhifə nömrəsi, 1-dən başlayır (default: 1)";
                    operation.Parameters[2].Description = "Bir səhifədə neçə bron göstərilsin (default: 10, maksimum: 100)";
                    return operation;
                });

            group.MapGet("/day", GetBookingsByDate)
                .RequireAuthorization()
                .WithOpenApi(operation =>
                {
                    operation.Parameters[0].Description = "Baxılacaq gün (saat hissəsi nəzərə alınmır, yalnız tarix)";
                    return operation;
                });
        }

        private static async Task<IResult> CreateBooking(CreateBookingRequest request, ClaimsPrincipal user, IMediator mediator)
        {
            var organiserId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var organiserName = user.FindFirstValue(ClaimTypes.Name) ?? organiserId;

            var command = new CreateBookingCommand(
                request.RoomId, request.Title, request.StartTime, request.EndTime,
                organiserId, organiserName, request.Participants);

            var result = await mediator.Send(command);
            return Results.Created($"/api/bookings/{result.Id}", result);
        }

        private static async Task<IResult> UpdateBooking(long id, UpdateBookingRequest request, ClaimsPrincipal user, IMediator mediator)
        {
            var currentUserId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var isAdmin = user.IsInRole("Admin");

            var command = new UpdateBookingCommand(
                id, request.Title, request.StartTime, request.EndTime, currentUserId, isAdmin, request.Participants);

            var result = await mediator.Send(command);
            return Results.Ok(result);
        }

        private static async Task<IResult> CancelBooking(long id, ClaimsPrincipal user, IMediator mediator)
        {
            var currentUserId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var isAdmin = user.IsInRole("Admin");

            var result = await mediator.Send(new CancelBookingCommand(id, currentUserId, isAdmin));
            return Results.Ok(result);
        }

        private static async Task<IResult> GetAvailableRooms(
            IMediator mediator, DateTime startTime, DateTime endTime,
            int? minCapacity, long? floorId, long[]? equipmentIds)
        {
            var query = new GetAvailableRoomsQuery(startTime, endTime, minCapacity, floorId, equipmentIds?.ToList());
            var result = await mediator.Send(query);
            return Results.Ok(result);
        }

        private static async Task<IResult> GetRoomCalendar(long roomId, IMediator mediator, DateTime from, DateTime to)
        {
            var result = await mediator.Send(new GetRoomCalendarQuery(roomId, from, to));
            return Results.Ok(result);
        }

        private static async Task<IResult> GetMyBookings(
            IMediator mediator, ClaimsPrincipal user,
            bool upcomingOnly = false, int page = 1, int pageSize = 10)
        {
            var currentUserId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var result = await mediator.Send(new GetMyBookingsQuery(currentUserId, upcomingOnly, page, pageSize));
            return Results.Ok(result);
        }

        private static async Task<IResult> GetBookingsByDate(IMediator mediator, DateTime date)
        {
            var result = await mediator.Send(new GetBookingsByDateQuery(date));
            return Results.Ok(result);
        }
    }
}