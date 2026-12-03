using Mausam.Services;

var builder = WebApplication.CreateBuilder(args);
var port = Environment.GetEnvironmentVariable("PORT") ?? "10000";
builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

builder.Services.AddControllersWithViews();
builder.Services.AddHttpClient<IWeatherGateway, OpenMeteoGateway>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(30);
    client.DefaultRequestHeaders.UserAgent.ParseAdd("MausamWeather/1.0");
    client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
});

// NEW: nearby outing places (OpenStreetMap Overpass)
builder.Services.AddHttpClient<PlacesService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(25);
});

builder.Services.AddSingleton<IAdviceEngine, AdviceEngine>();
builder.Services.AddSingleton<ITideEstimator, LunarTideEstimator>();
builder.Services.AddSingleton<ISavedPlacesStore, CookieSavedPlacesStore>();
builder.Services.AddMemoryCache();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
