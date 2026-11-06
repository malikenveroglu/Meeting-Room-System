using MediatR;
using MeetingRoomSystem.Modules.Rooms.Entities;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetAllRooms;
using MeetingRoomSystem.Shared.Models;

namespace MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetPublicRooms
{
    public class GetPublicRoomsHandler : IRequestHandler<GetPublicRoomsQuery, PagedResult<PublicRoomResponse>>
    {
        private const int MaxPageSize = 50;
        private readonly IMediator _mediator;

        public GetPublicRoomsHandler(IMediator mediator)
        {
            _mediator = mediator;
        }

        public async Task<PagedResult<PublicRoomResponse>> Handle(
            GetPublicRoomsQuery request, CancellationToken cancellationToken)
        {
            var pageSize = Math.Clamp(request.PageSize, 1, MaxPageSize);

            var result = await _mediator.Send(new GetAllRoomsQuery(
                Search: request.Search,
                MinCapacity: request.MinCapacity,
                MaxCapacity: request.MaxCapacity,
                Tier: request.Tier,
                Type: request.Type,
                FloorId: request.FloorId,
                EquipmentIds: request.EquipmentIds,
                ExcludeType: request.Type is null ? RoomType.Coworking : (RoomType?)null,
                SortBy: request.SortBy,
                Descending: request.Descending,
                Page: request.Page,
                PageSize: pageSize), cancellationToken);

            var items = result.Items.Select(PublicRoomResponse.From).ToList();

            return new PagedResult<PublicRoomResponse>(items, result.Page, result.PageSize, result.TotalCount);
        }
    }
}