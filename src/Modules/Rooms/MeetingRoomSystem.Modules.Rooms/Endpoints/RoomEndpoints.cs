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
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetArchivedRooms;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Commands.HardDeleteRoom;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Rooms.Data;

namespace MeetingRoomSystem.Modules.Rooms.Endpoints
{
    public static class RoomEndpoints
    {
        public static void MapRoomEndpoints(this WebApplication app)
        {
            var group = app.MapGroup("/api/rooms").WithTags("Rooms");

            
            group.MapGet("/", GetAllRooms)
            .RequireAuthorization()
            .WithOpenApi(operation =>
            {
                operation.Parameters[0].Description = "Səhifə nömrəsi, 1-dən başlayır (default: 1)";
                operation.Parameters[1].Description = "Bir səhifədə neçə otaq göstərilsin (default: 10, maksimum: 100)";
                operation.Parameters[2].Description = "Otaq adında axtarış (məs. \"Konfrans\")";
                operation.Parameters[3].Description = "Minimum tutum (bundan çox tutumlu otaqlar çıxarılır)";
                operation.Parameters[4].Description = "Maksimum tutum (bundan az tutumlu otaqlar çıxarılır)";
                operation.Parameters[5].Description = "Mərtəbənin ID-si (GET /api/floors-dan əldə et)";
                operation.Parameters[6].Description = "Otaqda olmalı avadanlıqların ID-ləri (GET /api/equipment-dən əldə et) — hamısı eyni anda olmalıdır";
                operation.Parameters[7].Description = "Sıralama meyarı: Name, Capacity və ya FloorName";
                operation.Parameters[8].Description = "true = azalan sıra, false = artan sıra (default)";
                return operation;
            });

            group.MapGet("/{id}", GetRoomById).RequireAuthorization();
            group.MapPost("/", CreateRoom).RequireAuthorization(p => p.RequireRole("Admin"));
            group.MapGet("/archived", GetArchivedRooms).RequireAuthorization(p => p.RequireRole("Admin"));
            group.MapPut("/{id}", UpdateRoom).RequireAuthorization(p => p.RequireRole("Admin"));
            group.MapDelete("/{id}", DeleteRoom).RequireAuthorization(p => p.RequireRole("Admin"));
            group.MapDelete("/{id}/hard", HardDeleteRoom).RequireAuthorization(p => p.RequireRole("Admin"));
            group.MapPost("/{id}/photo", UploadRoomPhoto).RequireAuthorization(p => p.RequireRole("Admin"));
            group.MapDelete("/{id}/photo", DeleteRoomPhoto).RequireAuthorization(p => p.RequireRole("Admin"));
        }
        
        private static async Task<IResult> GetAllRooms(
                IMediator mediator,
                int page = 1,
                int pageSize = 10,
                string? search = null,
                int? minCapacity = null,
                int? maxCapacity = null,
                long? floorId = null,
                long[]? equipmentIds = null,
                RoomSortBy sortBy = RoomSortBy.Name,
                bool descending = false)
        {
            var query = new GetAllRoomsQuery(
                Search: search,
                MinCapacity: minCapacity,
                MaxCapacity: maxCapacity,
                FloorId: floorId,
                EquipmentIds: equipmentIds?.ToList(),
                SortBy: sortBy,
                Descending: descending,
                Page: page,
                PageSize: pageSize);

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

        private static async Task<IResult> GetArchivedRooms(IMediator mediator)
        {
            var result = await mediator.Send(new GetArchivedRoomsQuery());
            return Results.Ok(result);
        }

        private static async Task<IResult> HardDeleteRoom(long id, IMediator mediator)
        {
            var result = await mediator.Send(new HardDeleteRoomCommand(id));
            return Results.Ok(result);
        }

        private static async Task<IResult> UploadRoomPhoto(
    long id, IFormFile photo, IRoomsDbContext context, IWebHostEnvironment env, CancellationToken cancellationToken)
        {
            var room = await context.Rooms.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
            if (room == null)
                return Results.NotFound(new { error = "Otaq tapılmadı." });

            var savedUrl = await PhotoStorage.SaveAsync(photo, env, "rooms");
            if (savedUrl == null)
                return Results.BadRequest(new { error = "Yalnız jpg, jpeg, png və ya webp formatlı, 5MB-dan kiçik şəkil yükləyə bilərsiniz." });

            PhotoStorage.DeleteIfExists(room.PhotoUrl, env);
            room.PhotoUrl = savedUrl;
            room.UpdatedAt = DateTime.UtcNow;
            await context.SaveChangesAsync(cancellationToken);

            return Results.Ok(new { photoUrl = room.PhotoUrl });
        }

        private static async Task<IResult> DeleteRoomPhoto(
            long id, IRoomsDbContext context, IWebHostEnvironment env, CancellationToken cancellationToken)
        {
            var room = await context.Rooms.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
            if (room == null)
                return Results.NotFound(new { error = "Otaq tapılmadı." });

            PhotoStorage.DeleteIfExists(room.PhotoUrl, env);
            room.PhotoUrl = null;
            room.UpdatedAt = DateTime.UtcNow;
            await context.SaveChangesAsync(cancellationToken);

            return Results.Ok(new { photoUrl = (string?)null });
        }
    }
}