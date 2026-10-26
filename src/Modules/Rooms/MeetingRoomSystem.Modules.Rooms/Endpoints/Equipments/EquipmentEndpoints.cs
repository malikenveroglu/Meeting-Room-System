using MediatR;
using MeetingRoomSystem.Shared.Contracts;
using MeetingRoomSystem.Modules.Rooms.Data;
using MeetingRoomSystem.Modules.Rooms.Features.Equipment.Commands.CreateEquipment;
using MeetingRoomSystem.Modules.Rooms.Features.Equipment.Commands.DeleteEquipment;
using MeetingRoomSystem.Modules.Rooms.Features.Equipment.Commands.HardDeleteEquipment;
using MeetingRoomSystem.Modules.Rooms.Features.Equipment.Commands.RestoreEquipment;
using MeetingRoomSystem.Modules.Rooms.Features.Equipment.Commands.UpdateEquipment;
using MeetingRoomSystem.Modules.Rooms.Features.Equipment.Queries.GetAllEquipment;
using MeetingRoomSystem.Modules.Rooms.Features.Equipment.Queries.GetArchivedEquipment;
using MeetingRoomSystem.Modules.Rooms.Features.Equipment.Queries.GetEquipmentById;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace MeetingRoomSystem.Modules.Rooms.Endpoints
{
    public static class EquipmentEndpoints
    {
        public static void MapEquipmentEndpoints(this WebApplication app)
        {
            var group = app.MapGroup("/api/equipment").WithTags("Equipment");

            group.MapGet("/", GetAllEquipment)
                .RequireAuthorization()
                .WithOpenApi(operation =>
                {
                    operation.Parameters[0].Description = "Avadanlıq adında axtarış (məs. \"Proyektor\")";
                    return operation;
                });

            group.MapGet("/{id}", GetEquipmentById).RequireAuthorization();
            group.MapPost("/", CreateEquipment).RequireAuthorization(p => p.RequireRole("Admin"));
            group.MapGet("/archived", GetArchivedEquipment).RequireAuthorization(p => p.RequireRole("Admin"));
            group.MapPut("/{id}", UpdateEquipment).RequireAuthorization(p => p.RequireRole("Admin"));
            group.MapPut("/{id}/restore", RestoreEquipment).RequireAuthorization(p => p.RequireRole("Admin"));
            group.MapDelete("/{id}", DeleteEquipment).RequireAuthorization(p => p.RequireRole("Admin"));
            group.MapDelete("/{id}/hard", HardDeleteEquipment).RequireAuthorization(p => p.RequireRole("Admin"));
            group.MapPost("/{id}/photo", UploadEquipmentPhoto)
                 .RequireAuthorization(p => p.RequireRole("Admin"))
                 .DisableAntiforgery();
            group.MapDelete("/{id}/photo", DeleteEquipmentPhoto)
                 .RequireAuthorization(p => p.RequireRole("Admin"))
                 .DisableAntiforgery();
        }

        private static async Task<IResult> GetAllEquipment(IMediator mediator, string? search, int page = 1, int pageSize = 10)
        {
            var result = await mediator.Send(new GetAllEquipmentQuery(search, page, pageSize));
            return Results.Ok(result);
        }

        private static async Task<IResult> CreateEquipment(CreateEquipmentCommand command, IMediator mediator)
        {
            var result = await mediator.Send(command);
            return Results.Created($"/api/equipment/{result.Id}", result);
        }

        private static async Task<IResult> UpdateEquipment(long id, UpdateEquipmentCommand command, IMediator mediator)
        {
            var updateCommand = command with { Id = id };
            var result = await mediator.Send(updateCommand);
            return Results.Ok(result);
        }

        private static async Task<IResult> DeleteEquipment(long id, IMediator mediator)
        {
            var result = await mediator.Send(new DeleteEquipmentCommand(id));
            return Results.Ok(result);
        }

        private static async Task<IResult> RestoreEquipment(long id, IMediator mediator)
        {
            var result = await mediator.Send(new RestoreEquipmentCommand(id));
            return Results.Ok(result);
        }

        private static async Task<IResult> GetEquipmentById(long id, IMediator mediator)
        {
            var result = await mediator.Send(new GetEquipmentByIdQuery(id));
            return Results.Ok(result);
        }

        private static async Task<IResult> GetArchivedEquipment(IMediator mediator, string? search)
        {
            var result = await mediator.Send(new GetArchivedEquipmentQuery(search));
            return Results.Ok(result);
        }

        private static async Task<IResult> HardDeleteEquipment(long id, IMediator mediator)
        {
            var result = await mediator.Send(new HardDeleteEquipmentCommand(id));
            return Results.Ok(result);
        }

        private static async Task<IResult> UploadEquipmentPhoto(
            long id, IFormFile photo, IRoomsDbContext context, IWebHostEnvironment env, IMediator mediator, CancellationToken cancellationToken)
        {
            var equipment = await context.Equipment.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
            if (equipment == null)
                return Results.NotFound(new { error = "Avadanlıq tapılmadı." });

            var savedUrl = await PhotoStorage.SaveAsync(photo, env, "equipment");
            if (savedUrl == null)
                return Results.BadRequest(new { error = "Yalnız jpg, jpeg, png və ya webp formatlı, 5MB-dan kiçik şəkil yükləyə bilərsiniz." });

            var hadPhoto = !string.IsNullOrWhiteSpace(equipment.PhotoUrl);
            PhotoStorage.DeleteIfExists(equipment.PhotoUrl, env);
            equipment.PhotoUrl = savedUrl;
            equipment.UpdatedAt = DateTime.UtcNow;
            await context.SaveChangesAsync(cancellationToken);

            var uploaded = new AuditChangeList().Diff("Şəkil", hadPhoto ? "var" : "yoxdur", hadPhoto ? "dəyişdirildi" : "əlavə edildi");
            await mediator.Publish(
                new AuditNotification(AuditEntityTypes.Equipment, equipment.Id, equipment.Name, AuditActions.ImageChanged, uploaded.Items),
                cancellationToken);

            return Results.Ok(new { photoUrl = equipment.PhotoUrl });
        }

        private static async Task<IResult> DeleteEquipmentPhoto(
            long id, IRoomsDbContext context, IWebHostEnvironment env, IMediator mediator, CancellationToken cancellationToken)
        {
            var equipment = await context.Equipment.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
            if (equipment == null)
                return Results.NotFound(new { error = "Avadanlıq tapılmadı." });

            var hadPhotoBefore = !string.IsNullOrWhiteSpace(equipment.PhotoUrl);
            PhotoStorage.DeleteIfExists(equipment.PhotoUrl, env);
            equipment.PhotoUrl = null;
            equipment.UpdatedAt = DateTime.UtcNow;
            await context.SaveChangesAsync(cancellationToken);

            if (hadPhotoBefore)
            {
                var removed = new AuditChangeList().Diff("Şəkil", "var", "silindi");
                await mediator.Publish(
                    new AuditNotification(AuditEntityTypes.Equipment, equipment.Id, equipment.Name, AuditActions.ImageChanged, removed.Items),
                    cancellationToken);
            }

            return Results.Ok(new { photoUrl = (string?)null });
        }
    }
}