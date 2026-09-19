using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.AspNetCore.Routing;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Commands.CreateRoom;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Commands.UpdateRoom;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Commands.DeleteRoom;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetAllRooms;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetRoomById;

namespace MeetingRoomSystem.Modules.Rooms.Endpoints
{
    public static class RoomEndpoints
    {
        public static void MapRoomEndpoints(this WebApplication app)
        {
            var group = app.MapGroup("/api/rooms").WithTags("Rooms");

            // F1: otaq kataloqu — axtarış + filtr + sıralama, hamısı birlikdə kombinə oluna bilər.
            group.MapGet("/", GetAllRooms)
            .RequireAuthorization()
            .WithOpenApi(operation =>
            {
                operation.Parameters[0].Description = "Səhifə nömrəsi, 1-dən başlayır (default: 1)";
                operation.Parameters[1].Description = "Bir səhifədə neçə otaq göstərilsin (default: 10, maksimum: 100)";
                operation.Parameters[2].Description = "Otaq adında axtarış (məs. \"Konfrans\")";
                operation.Parameters[3].Description = "Minimum tutum (bundan az tutumlu otaqlar çıxarılır)";
                operation.Parameters[4].Description = "Maksimum tutum (bundan çox tutumlu otaqlar çıxarılır)";
                operation.Parameters[5].Description = "Mərtəbənin ID-si (GET /api/floors-dan əldə et)";
                operation.Parameters[6].Description = "Otaqda olmalı avadanlıqların ID-ləri (GET /api/equipment-dən əldə et) — hamısı eyni anda olmalıdır";
                operation.Parameters[7].Description = "Sıralama meyarı: Name, Capacity və ya FloorName";
                operation.Parameters[8].Description = "true = azalan sıra, false = artan sıra (default)";
                return operation;
            });

            group.MapGet("/{id}", GetRoomById).RequireAuthorization();

            // F8: yalnız Admin — otaq idarəetməsi
            group.MapPost("/", CreateRoom).RequireAuthorization(p => p.RequireRole("Admin"));
            group.MapPut("/{id}", UpdateRoom).RequireAuthorization(p => p.RequireRole("Admin"));
            group.MapDelete("/{id}", DeleteRoom).RequireAuthorization(p => p.RequireRole("Admin"));
        }

        private static async Task<IResult> GetAllRooms(
                IMediator mediator,
                string? search,
                int? minCapacity,
                int? maxCapacity,
                long? floorId,
                long[]? equipmentIds,
                RoomSortBy sortBy = RoomSortBy.Name,
                bool descending = false,
                int page = 1,
                int pageSize = 10)
        {
            var query = new GetAllRoomsQuery(
                search,
                minCapacity,
                maxCapacity,
                floorId,
                equipmentIds?.ToList(),
                sortBy,
                descending,
                page,
                pageSize);

            var result = await mediator.Send(query);
            return Results.Ok(result);
        }

        private static async Task<IResult> GetRoomById(long id, IMediator mediator)
        {
            var result = await mediator.Send(new GetRoomByIdQuery(id));
            return Results.Ok(result);
        }

        private static async Task<IResult> CreateRoom(CreateRoomCommand command, IMediator mediator)
        {
            var result = await mediator.Send(command);
            return Results.Created($"/api/rooms/{result.Id}", result);
        }

        private static async Task<IResult> UpdateRoom(long id, UpdateRoomCommand command, IMediator mediator)
        {
            var updateCommand = command with { Id = id };
            var result = await mediator.Send(updateCommand);
            return Results.Ok(result);
        }

        private static async Task<IResult> DeleteRoom(long id, IMediator mediator)
        {
            var result = await mediator.Send(new DeleteRoomCommand(id));
            return Results.Ok(result);
        }
    }
}