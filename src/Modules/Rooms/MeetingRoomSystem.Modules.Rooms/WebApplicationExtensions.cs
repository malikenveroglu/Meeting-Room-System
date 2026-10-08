using Microsoft.AspNetCore.Builder;
using MeetingRoomSystem.Modules.Rooms.Endpoints;

namespace MeetingRoomSystem.Modules.Rooms
{
    public static class WebApplicationExtensions
    {
        public static void MapRoomsModule(this WebApplication app)
        {
            app.MapRoomEndpoints();
            app.MapPublicRoomEndpoints();
            app.MapFloorEndpoints();
            app.MapEquipmentEndpoints();
        }
    }
}
