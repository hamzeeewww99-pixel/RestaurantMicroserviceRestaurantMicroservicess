using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RestaurantWeb.Data;
using RestaurantWeb.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<AuthDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("AuthConnection")));
builder.Services.AddSingleton<PasswordHasher<AppUser>>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.Cookie.Name = "RestaurantWeb.Auth";
        options.SlidingExpiration = true;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
    });
builder.Services.AddAuthorization();

string restaurantUrl = builder.Configuration["ServiceUrls:Restaurant"] ?? "http://localhost:5101/";
string orderUrl = builder.Configuration["ServiceUrls:Order"] ?? "http://localhost:5102/";
string courierUrl = builder.Configuration["ServiceUrls:Courier"] ?? "http://localhost:5103/";
string paymentUrl = builder.Configuration["ServiceUrls:Payment"] ?? "https://localhost:7256/";

builder.Services.AddHttpClient("Restaurant", client => client.BaseAddress = new Uri(restaurantUrl));
builder.Services.AddHttpClient("Order", client => client.BaseAddress = new Uri(orderUrl));
builder.Services.AddHttpClient("Courier", client => client.BaseAddress = new Uri(courierUrl));
builder.Services.AddHttpClient("Payment", client => client.BaseAddress = new Uri(paymentUrl))
    .ConfigurePrimaryHttpMessageHandler(() =>
    {
        var handler = new HttpClientHandler();
        // Local development only: ASP.NET Core's local HTTPS certificate may not be trusted by HttpClient.
        if (builder.Environment.IsDevelopment())
            handler.ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator;
        return handler;
    });

var app = builder.Build();

// Create the separate authentication database and insert demo accounts once.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
    await db.Database.EnsureCreatedAsync();
    if (!await db.Users.AnyAsync())
    {
        var hasher = scope.ServiceProvider.GetRequiredService<PasswordHasher<AppUser>>();
        var demoUsers = new[]
        {
            new AppUser { Username = "admin", DisplayName = "Restaurant Administrator", Role = "Admin", LinkedEntityId = 1 },
            new AppUser { Username = "customer", DisplayName = "Alex Ivanov", Role = "Customer" },
            new AppUser { Username = "courier", DisplayName = "Ivan Petrov", Role = "Courier", LinkedEntityId = 1 }
        };
        var passwords = new[] { "Admin123!", "Customer123!", "Courier123!" };
        for (int i = 0; i < demoUsers.Length; i++)
        {
            demoUsers[i].PasswordHash = hasher.HashPassword(demoUsers[i], passwords[i]);
            db.Users.Add(demoUsers[i]);
        }
        await db.SaveChangesAsync();
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
