# Rooms modulu — 2-ci addımda doldurulacaq

Bu modul F1 (otaq kataloqu) və F8-in otaq/mərtəbə/avadanlıq hissəsini daşıyacaq.

Gözlənilən struktur (Products modulunun eynisi):
```
Data/           → RoomsDbContext, IAppDbContext, Configurations/
Entities/       → Room, Floor, Equipment, BaseEntity
Features/
  Rooms/Commands/{CreateRoom,UpdateRoom,DeleteRoom}/
  Rooms/Queries/{GetAllRooms,GetRoomById}/
Endpoints/      → RoomEndpoints.cs (Minimal API)
Validators/     → CreateRoomValidator və s.
ServiceCollectionExtensions.cs → AddRoomsModule(services, connectionString)
```
