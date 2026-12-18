using Microsoft.EntityFrameworkCore;
using MicroserviceOrder.Data;

using Microsoft.Extensions.DependencyInjection;
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddHttpClient("RestaurantService", client =>
{
    client.BaseAddress = new Uri("http://localhost:5101/");
});

builder.Services.AddDbContext<OrderContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

var app = builder.Build();

app.MapControllers();

app.Run();