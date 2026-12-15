using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StokSiparis.Core.Data;
using StokSiparis.Core.Import;
using StokSiparis.Core.Services;

namespace StokSiparis.Core;

// API'nin Program.cs'inde tek satırla bütün Core servislerini kaydetmek için
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddStokSiparisCore(this IServiceCollection services, string connectionString)
    {
        // Scoped: her HTTP isteği kendi DbContext'ini ve servislerini alır, istek bitince atılır
        services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));

        services.AddSingleton(TimeProvider.System);   // gerçek saat (testte sahte saat verilebilir)
        services.AddScoped<ProductService>();
        services.AddScoped<DealerService>();
        services.AddScoped<OrderService>();
        services.AddScoped<ReportService>();
        services.AddScoped<ProductImportService>();
        return services;
    }
}
