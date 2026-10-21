using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.AspNetCore.Routing;
using Microsoft.OpenApi.Any;
using System.Security.Claims;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CreateBooking;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.UpdateBooking;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.ExtendBooking;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CancelBooking;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.CancelUpcomingByOrganiser;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetAvailableRooms;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetRoomCalendar;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetMyBookings;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetBookingsByDate;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetAllBookings;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetBookingById;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetBookingHistory;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetBookingEditOptions;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetCustomerStats;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Modules.Booking.Services;
using MeetingRoomSystem.Modules.Identity.Features.Users.Queries.GetUserById;
using MeetingRoomSystem.Modules.Rooms.Entities;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.ApproveBooking;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Commands.RejectBooking;

namespace MeetingRoomSystem.Modules.Booking.Endpoints
{
    public static class BookingEndpoints
    {
        public static void MapBookingEndpoints(this WebApplication app)
        {
            var group = app.MapGroup("/api/bookings").WithTags("Bookings");

            group.MapGet("/available", GetAvailableRooms)
                .RequireAuthorization()
                .WithOpenApi(operation =>
                {
                    operation.Parameters[0].Description = "Aralığın başlanğıcı (Bakı yerli vaxtı, məs. 2026-09-27T10:00:00)";
                    operation.Parameters[0].Example = new OpenApiString("2026-09-27T10:00:00");
                    operation.Parameters[1].Description = "Aralığın sonu (Bakı yerli vaxtı, məs. 2026-09-27T10:00:00)";
                    operation.Parameters[1].Example = new OpenApiString("2026-09-27T10:00:00");
                    operation.Parameters[2].Description = "Minimum tutum";
                    operation.Parameters[3].Description = "Mərtəbənin ID-si";
                    operation.Parameters[4].Description = "Otaqda olmalı avadanlıqların ID-ləri — hamısı eyni anda olmalıdır";
                    return operation;
                });

            group.MapPost("/", CreateBooking).RequireAuthorization();

            group.MapGet("/rooms/{roomId}/calendar", GetRoomCalendar)
                .RequireAuthorization(p => p.RequireRole("Admin"))
                .WithOpenApi(operation =>
                {
                    operation.Parameters[1].Description = "Aralığın başlanğıcı (Bakı yerli vaxtı, məs. 2026-09-27T10:00:00)";
                    operation.Parameters[1].Example = new OpenApiString("2026-09-27T10:00:00");
                    operation.Parameters[2].Description = "Aralığın sonu (Bakı yerli vaxtı, məs. 2026-09-27T12:00:00)";
                    operation.Parameters[2].Example = new OpenApiString("2026-09-27T12:00:00");
                    return operation;
                });

            group.MapGet("/day", GetBookingsByDate)
                .RequireAuthorization(p => p.RequireRole("Admin"))
                .WithOpenApi(operation =>
                {
                    operation.Parameters[0].Description = "Baxılacaq gün (saat hissəsi nəzərə alınmır, yalnız tarix)";
                    return operation;
                });

            group.MapGet("/{id:long}/edit-options", GetBookingEditOptions).RequireAuthorization();

            group.MapGet("/{id:long}/history", GetBookingHistory).RequireAuthorization();

            group.MapGet("/{id}", GetBookingById).RequireAuthorization();

            group.MapGet("/my", GetMyBookings)
                .RequireAuthorization()
                .WithOpenApi(operation =>
                {
                    operation.Parameters[0].Description = "true = yalnız gələcək bronlar, false = hamısı (default)";
                    operation.Parameters[1].Description = "Səhifə nömrəsi, 1-dən başlayır (default: 1)";
                    operation.Parameters[2].Description = "Bir səhifədə neçə bron göstərilsin (default: 10, maksimum: 100)";
                    operation.Parameters[3].Description = "Statusa görə filtr: Confirmed (təsdiqlənib), Cancelled (ləğv edilib), Pending (gözləyir), Rejected (rədd edilib). Boş = hamısı";
                    return operation;
                });

            group.MapGet("/", GetAllBookings)
                .RequireAuthorization(p => p.RequireRole("Admin"))
                .WithOpenApi(operation =>
                {
                    operation.Parameters[0].Description = "Statusa görə filtr: Confirmed (təsdiqlənib), Cancelled (ləğv edilib), Pending (gözləyir), Rejected (rədd edilib). Boş = hamısı";
                    operation.Parameters[1].Description = "Aralığın başlanğıcı (Bakı yerli vaxtı, məs. 2026-09-01T00:00:00) — bundan sonra bitən bronlar";
                    operation.Parameters[2].Description = "Aralığın sonu (Bakı yerli vaxtı, məs. 2026-09-30T23:59:59) — bundan əvvəl başlayan bronlar";
                    operation.Parameters[3].Description = "Konkret otağın ID-si";
                    operation.Parameters[4].Description = "Konkret təşkilatçının ID-si (GUID)";
                    operation.Parameters[5].Description = "Bron başlığında axtarış";
                    operation.Parameters[6].Description = "Səhifə nömrəsi, 1-dən başlayır (default: 1)";
                    operation.Parameters[7].Description = "Bir səhifədə neçə bron göstərilsin (default: 10, maksimum: 100)";
                    return operation;
                });

            group.MapGet("/customer-stats", GetCustomerStats)
                .RequireAuthorization(p => p.RequireRole("Admin"));

            group.MapPost("/organisers/{organiserId}/cancel-upcoming", CancelUpcomingByOrganiser)
                .RequireAuthorization(p => p.RequireRole("Admin"));

            group.MapPost("/{id:long}/approve", ApproveBooking)
                .RequireAuthorization(p => p.RequireRole("Admin"));

            group.MapPost("/{id:long}/reject", RejectBooking)
                .RequireAuthorization(p => p.RequireRole("Admin"));

            group.MapPost("/{id:long}/change-request/approve", ApproveChange)
                .RequireAuthorization(p => p.RequireRole("Admin"));

            group.MapPost("/{id:long}/change-request/reject", RejectChange)
                .RequireAuthorization(p => p.RequireRole("Admin"));

            group.MapPost("/{id:long}/change-request/withdraw", WithdrawChange).RequireAuthorization();

            group.MapPost("/{id:long}/extend", ExtendBooking).RequireAuthorization();

            group.MapPut("/{id}", UpdateBooking).RequireAuthorization();

            group.MapDelete("/{id}", CancelBooking).RequireAuthorization();
        }

        private static async Task<IResult> GetAvailableRooms(
            IMediator mediator, DateTime startTime, DateTime endTime,
            int? minCapacity, long? floorId, long[]? equipmentIds, RoomType? roomType)
        {
            var query = new GetAvailableRoomsQuery(startTime, endTime, minCapacity, floorId, equipmentIds?.ToList(), roomType);
            var result = await mediator.Send(query);
            return Results.Ok(result);
        }

        private static async Task<IResult> CreateBooking(CreateBookingRequest request, ClaimsPrincipal user, IMediator mediator)
        {
            var organiserId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var organiserName = user.FindFirstValue(ClaimTypes.Name) ?? organiserId;

            if (!string.IsNullOrWhiteSpace(request.OrganiserId) && user.IsInRole("Admin"))
            {
                var targetUser = await mediator.Send(new GetUserByIdQuery(request.OrganiserId));
                organiserId = targetUser.Id;
                organiserName = $"{targetUser.Name} {targetUser.Surname}".Trim();
            }

            var command = new CreateBookingCommand(
                request.RoomId, request.Title, request.StartTime, request.EndTime, request.Type,
                organiserId, organiserName, request.Participants, user.IsInRole("Admin"), request.Note);

            var result = await mediator.Send(command);
            return Results.Created($"/api/bookings/{result.Id}", result);
        }

        private static async Task<IResult> ExtendBooking(long id, ExtendBookingRequest request, ClaimsPrincipal user, IMediator mediator)
        {
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var userName = user.FindFirstValue(ClaimTypes.Name) ?? userId;

            var result = await mediator.Send(new ExtendBookingCommand(id, request.NewEndTime, userId, userName));
            return Results.Created($"/api/bookings/{result.Id}", result);
        }

        private static async Task<IResult> GetRoomCalendar(long roomId, IMediator mediator, DateTime from, DateTime to)
        {
            var result = await mediator.Send(new GetRoomCalendarQuery(roomId, from, to));
            return Results.Ok(result);
        }

        private static async Task<IResult> GetBookingsByDate(IMediator mediator, DateTime date)
        {
            var result = await mediator.Send(new GetBookingsByDateQuery(date));
            return Results.Ok(result);
        }

        private static async Task<IResult> GetBookingHistory(long id, ClaimsPrincipal user, IMediator mediator)
        {
            var currentUserId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var isAdmin = user.IsInRole("Admin");

            var result = await mediator.Send(new GetBookingHistoryQuery(id, currentUserId, isAdmin));
            return Results.Ok(result);
        }

        private static async Task<IResult> GetBookingById(long id, ClaimsPrincipal user, IMediator mediator)
        {
            var currentUserId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var isAdmin = user.IsInRole("Admin");

            var result = await mediator.Send(new GetBookingByIdQuery(id, currentUserId, isAdmin));
            return Results.Ok(result);
        }

        private static async Task<IResult> GetBookingEditOptions(
            long id, DateTime startTime, DateTime endTime, BookingType type, int? participantCount,
            ClaimsPrincipal user, IMediator mediator)
        {
            var currentUserId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var isAdmin = user.IsInRole("Admin");

            var result = await mediator.Send(new GetBookingEditOptionsQuery(
                id, startTime, endTime, type, participantCount, currentUserId, isAdmin));
            return Results.Ok(result);
        }

        private static async Task<IResult> GetMyBookings(
            IMediator mediator, ClaimsPrincipal user,
            bool upcomingOnly = false, int page = 1, int pageSize = 10, BookingStatus? status = null,
            DateTime? dateFrom = null, DateTime? dateTo = null, string? search = null, bool sortAscending = false)
        {
            var currentUserId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var result = await mediator.Send(new GetMyBookingsQuery(
                currentUserId, upcomingOnly, page, pageSize, status, dateFrom, dateTo, search, sortAscending));
            return Results.Ok(result);
        }

        private static async Task<IResult> GetAllBookings(
            IMediator mediator,
            BookingStatus? status, DateTime? dateFrom, DateTime? dateTo,
            long? roomId, string? organiserId, string? search,
            int page = 1, int pageSize = 10, bool sortAscending = false, bool? hasChangeRequest = null)
        {
            var query = new GetAllBookingsQuery(status, dateFrom, dateTo, roomId, organiserId, search, page, pageSize, sortAscending, hasChangeRequest);
            var result = await mediator.Send(query);
            return Results.Ok(result);
        }

        private static async Task<IResult> GetCustomerStats(IMediator mediator, string[]? organiserIds)
        {
            var result = await mediator.Send(new GetCustomerStatsQuery(organiserIds ?? Array.Empty<string>()));
            return Results.Ok(result);
        }

        private static async Task<IResult> CancelUpcomingByOrganiser(
            string organiserId, CancelUpcomingRequest request, IMediator mediator)
        {
            var result = await mediator.Send(new CancelUpcomingByOrganiserCommand(organiserId, request.Reason));
            return Results.Ok(result);
        }

        private static async Task<IResult> UpdateBooking(long id, UpdateBookingRequest request, ClaimsPrincipal user, IMediator mediator)
        {
            var currentUserId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var isAdmin = user.IsInRole("Admin");

            var command = new UpdateBookingCommand(
                id, request.Title, request.StartTime, request.EndTime, request.Type, currentUserId, isAdmin,
                request.Participants, request.RoomId);
            var result = await mediator.Send(command);
            return Results.Ok(result);
        }

        private static async Task<IResult> CancelBooking(long id, string? reason, ClaimsPrincipal user, IMediator mediator)
        {
            var currentUserId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var isAdmin = user.IsInRole("Admin");

            var result = await mediator.Send(new CancelBookingCommand(id, currentUserId, isAdmin, reason));
            return Results.Ok(result);
        }

        private static async Task<IResult> ApproveBooking(long id, IMediator mediator)
        {
            var result = await mediator.Send(new ApproveBookingCommand(id));
            return Results.Ok(result);
        }

        private static async Task<IResult> ApproveChange(long id, IBookingChangeService changes, CancellationToken ct)
        {
            var result = await changes.ApproveAsync(id, ct);
            return Results.Ok(result);
        }

        private static async Task<IResult> RejectChange(
            long id, RejectBookingRequest request, IBookingChangeService changes, CancellationToken ct)
        {
            var result = await changes.RejectAsync(id, request.Reason, ct);
            return Results.Ok(result);
        }

        private static async Task<IResult> WithdrawChange(
            long id, ClaimsPrincipal user, IBookingChangeService changes, CancellationToken ct)
        {
            var currentUserId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var result = await changes.WithdrawAsync(id, currentUserId, user.IsInRole("Admin"), ct);
            return Results.Ok(result);
        }

        private static async Task<IResult> RejectBooking(long id, RejectBookingRequest request, IMediator mediator)
        {
            var result = await mediator.Send(new RejectBookingCommand(id, request.Reason));
            return Results.Ok(result);
        }
    }
}