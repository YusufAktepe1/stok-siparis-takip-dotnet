using Microsoft.EntityFrameworkCore;
using StokSiparis.Core.Entities;

namespace StokSiparis.Core.Data;

// DbContext = veritabanıyla konuşan nesne (Python'daki SQLAlchemy Session'a benzer).
// Tablolar database/*.sql scriptleriyle oluşturuldu (database-first);
// burada sadece C# sınıflarını o tablolara EŞLEŞTİRİYORUZ, migration kullanmıyoruz.
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    // Her DbSet bir tabloyu temsil eder: db.Products.Where(...) -> SELECT ... FROM Products WHERE ...
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Dealer> Dealers => Set<Dealer>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();

    // View'lar (sadece okunur)
    public DbSet<CriticalStockItem> CriticalStockItems => Set<CriticalStockItem>();
    public DbSet<OrderSummary> OrderSummaries => Set<OrderSummary>();

    // Genel kural: bütün decimal alanlar DECIMAL(18,2) (SP sonuçları dahil)
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Configurations klasöründeki bütün IEntityTypeConfiguration sınıflarını uygula
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    // Stored procedure: aylık satış raporu.
    // $"..{year}.." EF tarafından PARAMETREYE çevrilir (SQL injection'a karşı güvenli).
    public Task<List<MonthlySales>> GetMonthlySalesAsync(int year, CancellationToken ct = default) =>
        Set<MonthlySales>()
            .FromSql($"EXEC dbo.sp_MonthlySalesReport @Year = {year}")
            .ToListAsync(ct);
}
