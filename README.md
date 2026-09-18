# Meeting Room Booking System

Modular Monolit backend (ASP.NET Core, MediatR CQRS-lite) + ayrı MVC frontend (HttpClient ilə bağlanır).

## Struktur

```
MeetingRoomSystem.Api/          → Backend, JSON qaytarır, Swagger/Scalar
MeetingRoomSystem.Web/           → Frontend, MVC, HttpClient ilə Api-ya bağlanır
src/Modules/
  Identity/     → Qeydiyyat, login, JWT, rollar (Employee/Admin)   ✅ HAZIR (1-ci addım)
  Rooms/        → F1, F8: otaq kataloqu                              ⏳ 2-ci addımda
  Booking/      → F2-F7: əsas nüvə                                    ⏳ 3-cü addımda
```

## Hazırda işlək olan (1-ci addım)

## Hazırda işlək olan (1-ci addım)

- `POST /api/accounts/register` — qeydiyyat (default rol: Employee)
- `POST /api/accounts/login` — JWT token qaytarır
- `GET /api/accounts/me` — cari istifadəçi (token tələb edir)
- Rollar (`Employee`, `Admin`) tətbiq başlayanda avtomatik yaradılır
- Default admin hesabı (`appsettings.json` → `DefaultAdmin`) avtomatik seed olunur
- Qlobal exception-handling middleware (`MeetingRoomSystem.Api/Middleware`) — bütün
  modullardan gələn `NotFoundException`/`ConflictException`/`ForbiddenException`-ı
  düzgün HTTP koduna çevirir (`src/Shared/MeetingRoomSystem.Shared`)
- FluentValidation — `RegisterDtoValidator`/`LoginDtoValidator` `AccountsController`-də
  `ValidateAndThrowAsync()` ilə çağırılır, xətalar 400 kimi qaytarılır

## İşə salmaq

```bash
# Api
cd MeetingRoomSystem.Api
dotnet ef database update   # Identity DB-ni yaratmaq üçün (əvvəlcə migration əlavə et: dotnet ef migrations add InitIdentity)
dotnet run

# Web (ayrı terminalda)
cd MeetingRoomSystem.Web
dotnet run
```

`appsettings.json`-da `Jwt:SecretKey`-i mütləq real, təsadüfi bir dəyərlə əvəz et (production üçün user-secrets və ya environment variable işlət).

## Növbəti addımlar

Bax: layihənin 8 addımlıq yol xəritəsi (əvvəlki söhbətdə).
2-ci addım: Rooms modulu (F1, F8) — Products modulunun eyni strukturu ilə (Data/Entities/Features/Endpoints/Validators).
