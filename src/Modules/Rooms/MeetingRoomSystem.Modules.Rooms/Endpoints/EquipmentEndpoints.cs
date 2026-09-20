using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using MeetingRoomSystem.Modules.Rooms.Features.Equipment.Commands.CreateEquipment;
using MeetingRoomSystem.Modules.Rooms.Features.Equipment.Commands.UpdateEquipment;
using MeetingRoomSystem.Modules.Rooms.Features.Equipment.Commands.DeleteEquipment;
using MeetingRoomSystem.Modules.Rooms.Features.Equipment.Queries.GetAllEquipment;
using MeetingRoomSystem.Modules.Rooms.Features.Equipment.Queries.GetEquipmentById;
using MeetingRoomSystem.Modules.Rooms.Features.Equipment.Queries.GetArchivedEquipment;
using MeetingRoomSystem.Modules.Rooms.Features.Equipment.Commands.HardDeleteEquipment;

namespace MeetingRoomSystem.Modules.Rooms.Endpoints
{
    public static class EquipmentEndpoints
    {
        public static void MapEquipmentEndpoints(this WebApplication app)
        {
            var group = app.MapGroup("/api/equipment").WithTags("Equipment");

            // F1: bütün istifadəçilər avadanlıq siyahısını görə bilər (otaq filtrləmək üçün)
            // /api/equipment?search=proyektor
            group.MapGet("/", GetAllEquipment)
                .RequireAuthorization()
                .WithOpenApi(operation =>
                {
                    operation.Parameters[0].Description = "Avadanlıq adında axtarış (məs. \"Proyektor\")";
                    return operation;
                });

            // F8: redaktə formunu doldurmaq üçün tək avadanlığı gətirir
            group.MapGet("/{id}", GetEquipmentById).RequireAuthorization();

            // F8: yalnız Admin — avadanlıq idarəetməsi
            group.MapPost("/", CreateEquipment).RequireAuthorization(p => p.RequireRole("Admin"));
            group.MapPut("/{id}", UpdateEquipment).RequireAuthorization(p => p.RequireRole("Admin"));
            group.MapDelete("/{id}", DeleteEquipment).RequireAuthorization(p => p.RequireRole("Admin"));
            group.MapGet("/archived", GetArchivedEquipment).RequireAuthorization(p => p.RequireRole("Admin"));
            group.MapDelete("/{id}/hard", HardDeleteEquipment).RequireAuthorization(p => p.RequireRole("Admin"));
        }

        private static async Task<IResult> GetAllEquipment(IMediator mediator, string? search)
        {
            var result = await mediator.Send(new GetAllEquipmentQuery(search));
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

        private static async Task<IResult> GetEquipmentById(long id, IMediator mediator)
        {
            var result = await mediator.Send(new GetEquipmentByIdQuery(id));
            return Results.Ok(result);
        }
        private static async Task<IResult> GetArchivedEquipment(IMediator mediator)
        {
            var result = await mediator.Send(new GetArchivedEquipmentQuery());
            return Results.Ok(result);
        }

        private static async Task<IResult> HardDeleteEquipment(long id, IMediator mediator)
        {
            var result = await mediator.Send(new HardDeleteEquipmentCommand(id));
            return Results.Ok(result);
        }
    }
}