using MeetingRoomSystem.Api.Middleware;
using MeetingRoomSystem.Modules.Identity;
using MeetingRoomSystem.Modules.Rooms;
using MeetingRoomSystem.Modules.Booking;
using MeetingRoomSystem.Modules.Analytics;
using MediatR;
using MeetingRoomSystem.Shared.Behaviors;
using Microsoft.AspNetCore.Authorization;
using MeetingRoomSystem.Api.Email;
using MeetingRoomSystem.Api.Logging;

var builder = WebApplication.CreateBuilder(args);

builder.AddAppLogging("api");

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        // Enum-lar JSON-da rəqəm (0,1,2) yox, ad ("Name","Capacity"...) kimi gedib-gəlsin —
        // həm oxunaqlı olur, həm də Swagger UI-da dropdown kimi göstərilməsini təmin edir.
        options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
    });
builder.Services.AddEndpointsApiExplorer();

// Minimal API endpoint-ləri (Rooms/Booking) yuxarıdakı JsonOptions-dan yox, bu
// HttpJsonOptions-dan istifadə edir — ona görə eyni converter-i burda da qeyd etmək lazımdır.
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
});
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "Yalnız token-in özünü yapışdırın, \"Bearer \" yazmağa ehtiyac yoxdur — Swagger onu avtomatik əlavə edir",
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
    });
    options.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer",
                },
            },
            Array.Empty<string>()
        },
    });
});

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

builder.Services.AddIdentityModule(builder.Configuration);
builder.Services.AddRoomsModule(builder.Configuration.GetConnectionString("DefaultConnection")!);
builder.Services.AddBookingModule(builder.Configuration.GetConnectionString("DefaultConnection")!);
builder.Services.AddAnalyticsModule();
builder.Services.AddEmailInfrastructure(builder.Configuration);

// Bütün modulların MediatR sorğuları üçün validasiya bir dəfə burada qoşulur
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

// Sadə "server ayaqdadırmı?" yoxlaması
builder.Services.AddHealthChecks();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowWebClient", policy =>
    {
        policy.WithOrigins(builder.Configuration["WebClientUrl"] ?? "https://localhost:7100")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

Directory.CreateDirectory(Path.Combine(app.Environment.WebRootPath ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot"), "uploads", "rooms"));
Directory.CreateDirectory(Path.Combine(app.Environment.WebRootPath ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot"), "uploads", "equipment"));

await app.Services.SeedIdentityRolesAsync();

await app.Services.SeedDefaultAdminAsync();

// Sorğu qeydləri istisna tutucusundan əvvəl gəlir: istisna bir dəfə yazılır, sorğu sətrində isə yalnız status görünür.
app.UseAppRequestLogging();

app.UseGlobalExceptionHandling();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("AllowWebClient");
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.MapRoomsModule();

app.MapBookingModule();

app.MapAnalyticsModule();

app.MapHealthChecks("/health").AllowAnonymous();

app.Run();