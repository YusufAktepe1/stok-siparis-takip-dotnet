using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using StokSiparis.Api.Infrastructure;
using StokSiparis.Core;

var builder = WebApplication.CreateBuilder(args);

// ---------- Servisler (dependency injection kayıtları) ----------

// Veritabanı + iş servisleri. Bağlantı cümlesi: appsettings.json -> ConnectionStrings:StokSiparisDb
var connectionString = builder.Configuration.GetConnectionString("StokSiparisDb")
    ?? throw new InvalidOperationException("ConnectionStrings:StokSiparisDb ayarı bulunamadı.");
builder.Services.AddStokSiparisCore(connectionString);

builder.Services
    .AddControllers()
    // Enum'lar JSON'da sayı yerine ad olarak gitsin: "Shipped" (okunabilir, sıra değişse bozulmaz)
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
    // Doğrulama hatası olunca dönen cevabın başlığı Türkçe olsun
    .ConfigureApiBehaviorOptions(o => o.InvalidModelStateResponseFactory = context =>
        new BadRequestObjectResult(new ValidationProblemDetails(context.ModelState)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Gönderilen veriler geçersiz."
        }));

// OpenAPI (Swagger) belgesi de enum'ları ad olarak göstersin
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Merkezi hata yönetimi
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddOpenApi();

var app = builder.Build();

// ---------- İstek hattı (middleware sırası önemlidir) ----------

app.UseExceptionHandler();    // en başta: sonraki her adımdaki hatayı yakalar

// API belgesi: /openapi/v1.json, arayüzü: /swagger
app.MapOpenApi();
app.UseSwaggerUI(o =>
{
    o.SwaggerEndpoint("/openapi/v1.json", "Stok Sipariş API v1");
    o.DocumentTitle = "Stok ve Sipariş Takip API";
});
app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();

// Not: Uygulama kurum içi ağda HTTP ile çalışır. İnternete açılacaksa HTTPS
// (UseHttpsRedirection + sertifika) ve kimlik doğrulama eklenmelidir.

app.MapControllers();

app.Run();
