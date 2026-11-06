using MediatR;
using MeetingRoomSystem.Modules.Rooms.Entities;
using MeetingRoomSystem.Modules.Rooms.Features.Floors.Queries.GetAllFloors;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetAllRooms;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetPublicRoomById;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetPublicRooms;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetPublicRoomSummary;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace MeetingRoomSystem.Modules.Rooms.Endpoints
{
    public static class PublicRoomEndpoints
    {
        public static void MapPublicRoomEndpoints(this WebApplication app)
        {
            var group = app.MapGroup("/api/public/rooms")
                .WithTags("Public Rooms")
                .AllowAnonymous();

            group.MapGet("/", GetRooms);
            group.MapGet("/summary", GetSummary);
            group.MapGet("/{id:long}", GetRoom);

            var floors = app.MapGroup("/api/public/floors")
                .WithTags("Public Floors")
                .AllowAnonymous();

            floors.MapGet("/", GetFloors);
        }

        private static async Task<IResult> GetRooms(
            IMediator mediator,
            string? search = null,
            int? minCapacity = null,
            int? maxCapacity = null,
            RoomTier? tier = null,
            RoomType? type = null,
            RoomSortBy sortBy = RoomSortBy.Name,
            bool descending = false,
            int page = 1,
            int pageSize = 12,
            long? floorId = null,
            long[]? equipmentIds = null)
        {
            var result = await mediator.Send(new GetPublicRoomsQuery(
                search, minCapacity, maxCapacity, tier, type, sortBy, descending, page, pageSize, floorId,
                equipmentIds?.ToList()));
            return Results.Ok(result);
        }

        private static async Task<IResult> GetFloors(IMediator mediator)
        {
            var result = await mediator.Send(new GetAllFloorsQuery(PageSize: 1000));
            return Results.Ok(result.Items);
        }

        private static async Task<IResult> GetSummary(IMediator mediator)
        {
            var result = await mediator.Send(new GetPublicRoomSummaryQuery());
            return Results.Ok(result);
        }

        private static async Task<IResult> GetRoom(long id, IMediator mediator)
        {
            var result = await mediator.Send(new GetPublicRoomByIdQuery(id));
            return Results.Ok(result);
        }
    }
}