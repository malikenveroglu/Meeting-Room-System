using MediatR;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetPublicRooms;
using MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetRoomById;

namespace MeetingRoomSystem.Modules.Rooms.Features.Rooms.Queries.GetPublicRoomById
{
    public class GetPublicRoomByIdHandler : IRequestHandler<GetPublicRoomByIdQuery, PublicRoomResponse>
    {
        private readonly IMediator _mediator;

        public GetPublicRoomByIdHandler(IMediator mediator)
        {
            _mediator = mediator;
        }

        public async Task<PublicRoomResponse> Handle(
            GetPublicRoomByIdQuery request, CancellationToken cancellationToken)
        {
            var room = await _mediator.Send(new GetRoomByIdQuery(request.Id), cancellationToken);
            return PublicRoomResponse.From(room);
        }
    }
}