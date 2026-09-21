using MediatR;
using MeetingRoomSystem.Modules.Rooms.Features.Equipment.Commands.CreateEquipment;

namespace MeetingRoomSystem.Modules.Rooms.Features.Equipment.Queries.GetEquipmentById
{
    public record GetEquipmentByIdQuery(long Id) : IRequest<EquipmentResponse>;
}