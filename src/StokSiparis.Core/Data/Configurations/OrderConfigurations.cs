using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StokSiparis.Core.Entities;

namespace StokSiparis.Core.Data.Configurations;

public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> b)
    {
        b.ToTable("Orders");
        // C#'ta "Status" (enum), veritabanında "StatusId" (TINYINT)
        b.Property(x => x.Status).HasColumnName("StatusId");
        b.Property(x => x.OrderDate).HasDefaultValueSql("SYSDATETIME()");
        b.Property(x => x.Note).HasMaxLength(500);
        b.Property(x => x.RowVersion).IsRowVersion();
        b.Ignore(x => x.TotalAmount);

        b.HasOne(x => x.Dealer)
         .WithMany(d => d.Orders)
         .HasForeignKey(x => x.DealerId)
         .OnDelete(DeleteBehavior.Restrict);

        // Bir sipariş -> birçok satır. Sipariş silinince satırları da silinir.
        b.HasMany(x => x.Items)
         .WithOne(i => i.Order)
         .HasForeignKey(i => i.OrderId)
         .OnDelete(DeleteBehavior.Cascade);
    }
}

public class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> b)
    {
        b.ToTable("OrderItems");
        b.Property(x => x.UnitPrice).HasPrecision(18, 2);
        // SQL Server'ın hesapladığı sütun: EF asla yazmaz, kaydettikten sonra okur
        b.Property(x => x.LineTotal)
         .HasPrecision(18, 2)
         .HasComputedColumnSql("[Quantity] * [UnitPrice]", stored: true);
        b.HasIndex(x => new { x.OrderId, x.ProductId }).IsUnique();

        b.HasOne(x => x.Product)
         .WithMany()
         .HasForeignKey(x => x.ProductId)
         .OnDelete(DeleteBehavior.Restrict);
    }
}

public class StockMovementConfiguration : IEntityTypeConfiguration<StockMovement>
{
    public void Configure(EntityTypeBuilder<StockMovement> b)
    {
        b.ToTable("StockMovements");
        b.Property(x => x.Description).HasMaxLength(250);
        b.Property(x => x.CreatedAt).HasDefaultValueSql("SYSDATETIME()");

        b.HasOne(x => x.Product)
         .WithMany()
         .HasForeignKey(x => x.ProductId)
         .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.Order)
         .WithMany()
         .HasForeignKey(x => x.OrderId)
         .OnDelete(DeleteBehavior.Restrict);
    }
}

// ---------- View'lar: anahtarsız (keyless), sadece okunur ----------

public class CriticalStockItemConfiguration : IEntityTypeConfiguration<CriticalStockItem>
{
    public void Configure(EntityTypeBuilder<CriticalStockItem> b)
    {
        b.HasNoKey();
        b.ToView("vw_CriticalStock");
    }
}

// Stored procedure sonucu: ne tablo ne view, sadece FromSql ile doldurulur
public class MonthlySalesConfiguration : IEntityTypeConfiguration<MonthlySales>
{
    public void Configure(EntityTypeBuilder<MonthlySales> b)
    {
        b.HasNoKey();
        b.ToView(null);   // EF bir tablo/view aramasın
    }
}

public class OrderSummaryConfiguration : IEntityTypeConfiguration<OrderSummary>
{
    public void Configure(EntityTypeBuilder<OrderSummary> b)
    {
        b.HasNoKey();
        b.ToView("vw_OrderSummary");
        b.Property(x => x.TotalAmount).HasPrecision(18, 2);
    }
}
