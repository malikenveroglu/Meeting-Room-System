using MeetingRoomSystem.Modules.Identity;
using MeetingRoomSystem.Api.Middleware;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    // Swagger UI-da "Authorize" düyməsi ilə JWT token daxil etmək üçün
    options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "Yalnız token-in özünü yapışdırın, \"Bearer \" yazmağa ehtiyac yoxdur",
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

// Hər modul öz DbContext-ini, servislərini və (Identity üçün) auth sxemini özü qeydiyyatdan keçirir.
// Program.cs yalnız modulları bir yerə yığır, biznes məntiqi burda yazılmır.
builder.Services.AddIdentityModule(builder.Configuration);
// TODO (2-ci addım): builder.Services.AddRoomsModule(builder.Configuration.GetConnectionString("DefaultConnection")!);
// TODO (3-cü addım): builder.Services.AddBookingModule(builder.Configuration.GetConnectionString("DefaultConnection")!);

// CORS — MVC (Web) layihəsi fərqli portdan HttpClient ilə bura müraciət edəcək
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

// Rollar (Employee/Admin) DB-də yoxdursa, tətbiq başlayanda bir dəfə yaradılır
await app.Services.SeedIdentityRolesAsync();
await app.Services.SeedDefaultAdminAsync();

// Configure the HTTP request pipeline.
app.UseGlobalExceptionHandling();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("AllowWebClient");

app.UseAuthentication(); // Identity modulu qeydiyyatdan keçirib, sırası vacibdir: Authentication -> Authorization
app.UseAuthorization();

app.MapControllers();

// TODO (2-ci/3-cü addım): app.MapRoomEndpoints(); app.MapBookingEndpoints();

app.Run();
