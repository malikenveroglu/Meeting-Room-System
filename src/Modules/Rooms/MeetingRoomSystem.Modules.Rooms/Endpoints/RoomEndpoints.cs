using MediatR;
using MeetingRoomSystem.Modules.Rooms.Data;
using MeetingRoomSystem.Modules.Rooms.Entities;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Commands.CreateRoom;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Commands.DeleteRoom;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Commands.HardDeleteRoom;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Commands.UpdateRoom;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetAllRooms;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetArchivedRooms;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetRoomById;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Commands.RestoreRoom;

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
                operation.Parameters[1].Description = "Bir səhifədə neçə otaq göstərilsin (default: 10, maksimum: 1000)";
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
            group.MapPost("/", CreateRoom)
                 .RequireAuthorization(p => p.RequireRole("Admin"))
                 .DisableAntiforgery();
            group.MapGet("/archived", GetArchivedRooms).RequireAuthorization(p => p.RequireRole("Admin"));
            group.MapPut("/{id}", UpdateRoom).RequireAuthorization(p => p.RequireRole("Admin"));
            group.MapDelete("/{id}", DeleteRoom).RequireAuthorization(p => p.RequireRole("Admin"));
            group.MapDelete("/{id}/hard", HardDeleteRoom).RequireAuthorization(p => p.RequireRole("Admin"));
            group.MapPut("/{id}/restore", RestoreRoom).RequireAuthorization(p => p.RequireRole("Admin"));
            group.MapPost("/{id}/photos", UploadRoomPhotos)
                 .RequireAuthorization(p => p.RequireRole("Admin"))
                 .DisableAntiforgery();
            group.MapPut("/{id}/photos/{photoId:long}/main", SetMainRoomPhoto)
                .RequireAuthorization(p => p.RequireRole("Admin"))
                .DisableAntiforgery();
            group.MapPut("/{id}/photos/{photoId:long}", ReplaceRoomPhoto)
                .RequireAuthorization(p => p.RequireRole("Admin"))
                .DisableAntiforgery();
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
                bool descending = false,
                RoomTier? tier = null,
                decimal? minPricePerHour = null,
                decimal? maxPricePerHour = null)
        {
            var query = new GetAllRoomsQuery(
                Search: search,
                MinCapacity: minCapacity,
                MaxCapacity: maxCapacity,
                FloorId: floorId,
                EquipmentIds: equipmentIds?.ToList(),
                Tier: tier,
                MinPricePerHour: minPricePerHour,
                MaxPricePerHour: maxPricePerHour,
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

        //private static async Task<IResult> CreateRoom(CreateRoomCommand command, IMediator mediator)
        //{
        //    var result = await mediator.Send(command);
        //    return Results.Created($"/api/rooms/{result.Id}", result);
        //}

        private static async Task<IResult> CreateRoom(
            HttpRequest request, IMediator mediator, RoomsDbContext context,
            IWebHostEnvironment env, CancellationToken cancellationToken)
        {
            if (!request.HasFormContentType)
                return Results.BadRequest(new { error = "Sorğu multipart/form-data formatında olmalıdır (otaq məlumatları və şəkillər birlikdə göndərilir)." });

            var form = await request.ReadFormAsync(cancellationToken);

            var photos = form.Files.GetFiles("photos");
            if (photos.Count != MaxPhotosPerRoom)
                return Results.BadRequest(new
                {
                    error = $"Otaq üçün dəqiq {MaxPhotosPerRoom} şəkil yüklənməlidir (göndərilən: {photos.Count}). Birinci şəkil əsas olacaq."
                });

            var name = form["name"].ToString().Trim();

            if (!int.TryParse(form["capacity"].ToString(), out var capacity))
                return Results.BadRequest(new { error = "Tutum düzgün göndərilməyib." });

            if (!long.TryParse(form["floorId"].ToString(), out var floorId))
                return Results.BadRequest(new { error = "Mərtəbə düzgün göndərilməyib." });

            if (!Enum.TryParse<RoomTier>(form["tier"].ToString(), true, out var tier))
                return Results.BadRequest(new { error = "Tier Standard, Premium və ya VIP olmalıdır." });

            var equipmentIds = new List<long>();
            foreach (var raw in form["equipmentIds"])
            {
                if (!long.TryParse(raw, out var equipmentId))
                    return Results.BadRequest(new { error = "Avadanlıq ID-ləri düzgün göndərilməyib." });
                equipmentIds.Add(equipmentId);
            }

            var savedUrls = new List<string>();
            try
            {
                foreach (var photo in photos)
                {
                    var url = await PhotoStorage.SaveAsync(photo, env, "rooms");
                    if (url == null)
                    {
                        DeleteSavedFiles(savedUrls, env);
                        return Results.BadRequest(new
                        {
                            error = "Yalnız jpg, jpeg, png və ya webp formatlı, 5MB-dan kiçik şəkillər yükləyə bilərsiniz."
                        });
                    }
                    savedUrls.Add(url);
                }

                await using var tx = await context.Database.BeginTransactionAsync(cancellationToken);

                var created = await mediator.Send(
                    new CreateRoomCommand(name, capacity, floorId, equipmentIds, tier), cancellationToken);

                var now = DateTime.UtcNow;
                var photoEntities = savedUrls
                    .Select((url, index) => new RoomPhoto
                    {
                        RoomId = created.Id,
                        PhotoUrl = url,
                        IsMain = index == 0,  
                        CreatedAt = now.AddMilliseconds(index)
                    })
                    .ToList();

                context.RoomPhotos.AddRange(photoEntities);
                await context.SaveChangesAsync(cancellationToken);
                await tx.CommitAsync(cancellationToken);

                var response = created with
                {
                    Photos = photoEntities.Select(p => new RoomPhotoResponse(p.Id, p.PhotoUrl, p.IsMain)).ToList()
                };

                return Results.Created($"/api/rooms/{created.Id}", response);
            }
            catch
            {
                DeleteSavedFiles(savedUrls, env);
                throw;
            }
        }

        private static void DeleteSavedFiles(IEnumerable<string> urls, IWebHostEnvironment env)
        {
            foreach (var url in urls)
                PhotoStorage.DeleteIfExists(url, env);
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

        private static async Task<IResult> GetArchivedRooms(
                IMediator mediator,
                string? search = null,
                int? minCapacity = null,
                int? maxCapacity = null,
                long? floorId = null,
                long[]? equipmentIds = null,
                RoomTier? tier = null,
                decimal? minPricePerHour = null,
                decimal? maxPricePerHour = null)
        {
            var query = new GetArchivedRoomsQuery(
                Search: search,
                MinCapacity: minCapacity,
                MaxCapacity: maxCapacity,
                FloorId: floorId,
                EquipmentIds: equipmentIds?.ToList(),
                Tier: tier,
                MinPricePerHour: minPricePerHour,
                MaxPricePerHour: maxPricePerHour);

            var result = await mediator.Send(query);
            return Results.Ok(result);
        }

        private static async Task<IResult> HardDeleteRoom(long id, IMediator mediator)
        {
            var result = await mediator.Send(new HardDeleteRoomCommand(id));
            return Results.Ok(result);
        }

        private static async Task<IResult> RestoreRoom(long id, IMediator mediator)
        {
            var result = await mediator.Send(new RestoreRoomCommand(id));
            return Results.Ok(result);
        }

        private const int MaxPhotosPerRoom = 4;

        private static async Task<IResult> UploadRoomPhotos(
            long id, IFormFileCollection photos, IRoomsDbContext context, IWebHostEnvironment env, CancellationToken cancellationToken)
        {
            var room = await context.Rooms
                .Include(r => r.Photos)
                .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

            if (room == null)
                return Results.NotFound(new { error = "Otaq tapılmadı." });

            if (photos == null || photos.Count == 0)
                return Results.BadRequest(new { error = "Şəkil seçilməyib." });

            if (room.Photos.Count + photos.Count > MaxPhotosPerRoom)
                return Results.BadRequest(new
                {
                    error = $"Bir otaq üçün maksimum {MaxPhotosPerRoom} şəkil əlavə edilə bilər (hazırda {room.Photos.Count} var)."
                });

            var needsMain = !room.Photos.Any();
            var saved = new List<RoomPhoto>();

            foreach (var photo in photos)
            {
                var savedUrl = await PhotoStorage.SaveAsync(photo, env, "rooms");
                if (savedUrl == null)
                {
                    foreach (var s in saved)
                        PhotoStorage.DeleteIfExists(s.PhotoUrl, env);

                    return Results.BadRequest(new { error = "Yalnız jpg, jpeg, png və ya webp formatlı, 5MB-dan kiçik şəkillər yükləyə bilərsiniz." });
                }

                saved.Add(new RoomPhoto
                {
                    RoomId = room.Id,
                    PhotoUrl = savedUrl,
                    IsMain = needsMain && saved.Count == 0,
                    CreatedAt = DateTime.UtcNow
                });
            }

            context.RoomPhotos.AddRange(saved);
            room.UpdatedAt = DateTime.UtcNow;
            await context.SaveChangesAsync(cancellationToken);

            return Results.Ok(saved.Select(p => new RoomPhotoResponse(p.Id, p.PhotoUrl, p.IsMain)));
        }

        private static async Task<IResult> SetMainRoomPhoto(
            long id, long photoId, IRoomsDbContext context, CancellationToken cancellationToken)
        {
            var photos = await context.RoomPhotos
                .Where(p => p.RoomId == id)
                .ToListAsync(cancellationToken);

            var target = photos.FirstOrDefault(p => p.Id == photoId);
            if (target == null)
                return Results.NotFound(new { error = "Şəkil tapılmadı." });

            foreach (var p in photos)
                p.IsMain = p.Id == photoId;

            await context.SaveChangesAsync(cancellationToken);

            return Results.Ok();
        }

        private static async Task<IResult> ReplaceRoomPhoto(
    long id, long photoId, IFormFile photo, IRoomsDbContext context,
    IWebHostEnvironment env, CancellationToken cancellationToken)
        {
            var existing = await context.RoomPhotos
                .FirstOrDefaultAsync(p => p.Id == photoId && p.RoomId == id, cancellationToken);

            if (existing == null)
                return Results.NotFound(new { error = "Şəkil tapılmadı." });

            var newUrl = await PhotoStorage.SaveAsync(photo, env, "rooms");
            if (newUrl == null)
                return Results.BadRequest(new
                {
                    error = "Yalnız jpg, jpeg, png və ya webp formatlı, 5MB-dan kiçik şəkillər yükləyə bilərsiniz."
                });

            var oldUrl = existing.PhotoUrl;
            existing.PhotoUrl = newUrl;

            try
            {
                await context.SaveChangesAsync(cancellationToken);
            }
            catch
            {
                PhotoStorage.DeleteIfExists(newUrl, env);
                throw;
            }

            PhotoStorage.DeleteIfExists(oldUrl, env); 

            return Results.Ok(new RoomPhotoResponse(existing.Id, existing.PhotoUrl, existing.IsMain));
        }
    }
}