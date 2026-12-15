using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StokSiparis.Core.Entities;

namespace StokSiparis.Core.Data.Configurations;

// Fluent API: C# sınıfının tabloya nasıl eşleşeceğini kodla anlatıyoruz.
// Bunlar database/01_tables.sql ile BİREBİR aynı olmalı.

public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> b)
    {
        b.ToTable("Categories");
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.HasIndex(x => x.Name).IsUnique();
    }
}

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> b)
    {
        b.ToTable("Products");
        b.Property(x => x.Code).HasMaxLength(30).IsRequired();
        b.HasIndex(x => x.Code).IsUnique();
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.Brand).HasMaxLength(100).IsRequired();
        b.Property(x => x.PurchasePrice).HasPrecision(18, 2);
        b.Property(x => x.SalePrice).HasPrecision(18, 2);
        b.Property(x => x.CreatedAt).HasDefaultValueSql("SYSDATETIME()");
        b.Property(x => x.RowVersion).IsRowVersion();   // eşzamanlılık kontrolü

        b.Ignore(x => x.IsCritical);                    // veritabanında sütunu yok

        // Bir kategori -> birçok ürün
        b.HasOne(x => x.Category)
         .WithMany(c => c.Products)
         .HasForeignKey(x => x.CategoryId)
         .OnDelete(DeleteBehavior.Restrict);            // ürünü olan kategori silinemez
    }
}

public class DealerConfiguration : IEntityTypeConfiguration<Dealer>
{
    public void Configure(EntityTypeBuilder<Dealer> b)
    {
        b.ToTable("Dealers");
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.City).HasMaxLength(50).IsRequired();
        b.Property(x => x.Phone).HasMaxLength(20);
        b.Property(x => x.TaxNumber).HasMaxLength(11).IsUnicode(false).IsRequired(); // VARCHAR
        b.HasIndex(x => x.TaxNumber).IsUnique();
        b.Property(x => x.CreatedAt).HasDefaultValueSql("SYSDATETIME()");
    }
}
