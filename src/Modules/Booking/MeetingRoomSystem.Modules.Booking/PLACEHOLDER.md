# Booking modulu — 3-cü addımda doldurulacaq (əsas nüvə: F2, F3, F4, F5, F6, F7)

Otaq mövcudluğunu yoxlamaq üçün Rooms modulunun service-inə (ProjectReference ilə) bağlıdır,
amma birbaşa Rooms-un DB cədvəlinə girmir.

Gözlənilən struktur:
```
Data/           → BookingsDbContext
Entities/       → Booking (OrganizerId sahəsi F4 üçün vacibdir)
Features/
  Bookings/Commands/{CreateBooking,UpdateBooking,CancelBooking}/
  Bookings/Queries/{SearchAvailability,GetRoomCalendar,GetMyBookings}/
Endpoints/      → BookingEndpoints.cs
Validators/     → CreateBookingValidator
ServiceCollectionExtensions.cs → AddBookingModule(services, connectionString)
```

F6 (conflict detection) `CreateBookingCommandHandler.Handle()` daxilində,
booking yaradılmazdan əvvəl overlap sorğusu kimi işləyəcək.
