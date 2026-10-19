using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using MeetingRoomSystem.Modules.Booking.Entities;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetAvailableRooms;
using MeetingRoomSystem.Modules.Booking.Features.Bookings.Queries.GetRoomAvailability;
using MeetingRoomSystem.Modules.Rooms.Entities;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetPublicRooms;

namespace MeetingRoomSystem.Modules.Booking.Endpoints
{
    public static class PublicAvailabilityEndpoints
    {
        private const int MinMinutes = 30;
        private const int MaxMinutes = 24 * 60;

        public static void MapPublicAvailabilityEndpoints(this WebApplication app)
        {
            var group = app.MapGroup("/api/public/rooms")
                .WithTags("Public Availability")
                .AllowAnonymous();

            group.MapGet("/available", GetAvailableRooms);
            group.MapGet("/{roomId:long}/busy", GetBusySlots);
        }

        private static async Task<IResult> GetAvailableRooms(
            IMediator mediator,
            DateTime startTime,
            DateTime endTime,
            int? minCapacity,
            long? floorId,
            RoomType? roomType,
            long[]? equipmentIds = null)
        {
            if (endTime <= startTime)
                return Results.BadRequest(new { error = "Bitmə vaxtı başlanğıc vaxtından sonra olmalıdır." });

            var minutes = (endTime - startTime).TotalMinutes;
            if (minutes < MinMinutes)
                return Results.BadRequest(new { error = $"Saatlıq bron minimum {MinMinutes} dəqiqə olmalıdır." });

            if (minutes > MaxMinutes)
                return Results.BadRequest(new { error = "Saatlıq bron maksimum 24 saat ola bilər." });

            if (startTime <= BakuClock.Now)
                return Results.BadRequest(new { error = "Başlanğıc vaxtı keçmişdə ola bilməz." });

            if (roomType == RoomType.Coworking)
                return Results.Ok(new List<PublicRoomResponse>());

            var rooms = await mediator.Send(new GetAvailableRoomsQuery(
                startTime, endTime, minCapacity, floorId, equipmentIds?.ToList(), roomType));

            var result = rooms
                .Where(r => BookingTypeRules.IsAllowed(r.Type, BookingType.Hourly))
                .Select(PublicRoomResponse.From)
                .ToList();

            return Results.Ok(result);
        }

        private static async Task<IResult> GetBusySlots(long roomId, DateTime date, IMediator mediator, int? days)
        {
            var from = date.Date;
            var to = from.AddDays(Math.Clamp(days ?? 1, 1, 62));

            var result = await mediator.Send(new GetRoomAvailabilityQuery(roomId, from, to));
            return Results.Ok(result);
        }
    }
}
