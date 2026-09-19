var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

// Api layihəsinə HttpClient ilə bağlantı — bütün Controller-lər bunu inject edəcək
builder.Services.AddHttpClient("MeetingRoomApi", client =>
{
    var apiBaseUrl = builder.Configuration["ApiBaseUrl"] ?? "https://localhost:7000/";
    client.BaseAddress = new Uri(apiBaseUrl);
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
