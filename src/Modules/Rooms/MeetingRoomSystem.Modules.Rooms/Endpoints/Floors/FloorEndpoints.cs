using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using MeetingRoomSystem.Modules.Rooms.Features.Floors.Commands.CreateFloor;
using MeetingRoomSystem.Modules.Rooms.Features.Floors.Commands.UpdateFloor;
using MeetingRoomSystem.Modules.Rooms.Features.Floors.Commands.DeleteFloor;
using MeetingRoomSystem.Modules.Rooms.Features.Floors.Commands.RestoreFloor;
using MeetingRoomSystem.Modules.Rooms.Features.Floors.Queries.GetAllFloors;
using MeetingRoomSystem.Modules.Rooms.Features.Floors.Queries.GetFloorById;
using MeetingRoomSystem.Modules.Rooms.Features.Floors.Queries.GetArchivedFloors;
using MeetingRoomSystem.Modules.Rooms.Features.Floors.Commands.HardDeleteFloor;

namespace MeetingRoomSystem.Modules.Rooms.Endpoints
{
    public static class FloorEndpoints
    {
        public static void MapFloorEndpoints(this WebApplication app)
        {
            var group = app.MapGroup("/api/floors").WithTags("Floors");

            group.MapGet("/", GetAllFloors)
            .RequireAuthorization()
            .WithOpenApi(operation =>
            {
                operation.Parameters[0].Description = "Mərtəbə adında axtarış (məs. \"1-ci\")";
                return operation;
            });

            group.MapGet("/{id}", GetFloorById).RequireAuthorization();
            group.MapPost("/", CreateFloor).RequireAuthorization(p => p.RequireRole("Admin"));
            group.MapGet("/archived", GetArchivedFloors).RequireAuthorization(p => p.RequireRole("Admin"));
            group.MapPut("/{id}", UpdateFloor).RequireAuthorization(p => p.RequireRole("Admin"));
            group.MapPut("/{id}/restore", RestoreFloor).RequireAuthorization(p => p.RequireRole("Admin"));
            group.MapDelete("/{id}", DeleteFloor).RequireAuthorization(p => p.RequireRole("Admin"));
            group.MapDelete("/{id}/hard", HardDeleteFloor).RequireAuthorization(p => p.RequireRole("Admin"));
        }

        private static async Task<IResult> GetAllFloors(IMediator mediator, string? search, int page = 1, int pageSize = 10)
        {
            var result = await mediator.Send(new GetAllFloorsQuery(search, page, pageSize));
            return Results.Ok(result);
        }

        private static async Task<IResult> CreateFloor(CreateFloorCommand command, IMediator mediator)
        {
            var result = await mediator.Send(command);
            return Results.Created($"/api/floors/{result.Id}", result);
        }

        private static async Task<IResult> UpdateFloor(long id, UpdateFloorCommand command, IMediator mediator)
        {
            var updateCommand = command with { Id = id };
            var result = await mediator.Send(updateCommand);
            return Results.Ok(result);
        }

        private static async Task<IResult> DeleteFloor(long id, IMediator mediator)
        {
            var result = await mediator.Send(new DeleteFloorCommand(id));
            return Results.Ok(result);
        }

        private static async Task<IResult> RestoreFloor(long id, IMediator mediator)
        {
            var result = await mediator.Send(new RestoreFloorCommand(id));
            return Results.Ok(result);
        }

        private static async Task<IResult> GetFloorById(long id, IMediator mediator)
        {
            var result = await mediator.Send(new GetFloorByIdQuery(id));
            return Results.Ok(result);
        }

        private static async Task<IResult> GetArchivedFloors(IMediator mediator, string? search)
        {
            var result = await mediator.Send(new GetArchivedFloorsQuery(search));
            return Results.Ok(result);
        }

        private static async Task<IResult> HardDeleteFloor(long id, IMediator mediator)
        {
            var result = await mediator.Send(new HardDeleteFloorCommand(id));
            return Results.Ok(result);
        }
    }
}