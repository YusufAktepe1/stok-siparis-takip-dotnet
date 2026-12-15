using Microsoft.EntityFrameworkCore;
using StokSiparis.Core.Data;

var builder = WebApplication.CreateBuilder(args);

// Veritabanı: bağlantı cümlesi appsettings.json -> ConnectionStrings:StokSiparisDb
// AddDbContext, her HTTP isteği için yeni bir AppDbContext oluşturur (dependency injection).
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("StokSiparisDb")));

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
