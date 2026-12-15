using System.Text;
using Microsoft.EntityFrameworkCore;
using StokSiparis.Core.Data;
using StokSiparis.Core.Entities;

namespace StokSiparis.Core.Import;

// ERP entegrasyonu benzetimi: ERP'nin verdiği ürün listesi CSV'sini içe aktarır.
// Geçerli satırlar eklenir/güncellenir, hatalı satırlar raporlanır (hatalı satır yüzünden
// bütün dosya reddedilmez). Stok miktarına dokunulmaz: stok yalnızca hareketlerle değişir.
public class ProductImportService(AppDbContext db)
{
    static ProductImportService()
    {
        // Windows-1254 (Türkçe ANSI) gibi eski kod sayfalarını .NET'te kullanılabilir yapar
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public async Task<ImportResultDto> ImportAsync(byte[] fileContent, CancellationToken ct = default)
    {
        var text = DecodeText(fileContent);

        // Kategori adları: Türkçe kurallarıyla büyük/küçük harf duyarsız ("işlemci" = "İŞLEMCİ").
        // Sunucunun dil ayarına güvenmiyoruz, Türkçe karşılaştırıcıyı açıkça veriyoruz.
        var comparer = StringComparer.Create(System.Globalization.CultureInfo.GetCultureInfo("tr-TR"), ignoreCase: true);
        var categories = await db.Categories.ToDictionaryAsync(c => c.Name, c => c.Id, comparer, ct);

        var parsed = ProductCsvParser.Parse(text, categories.Keys.ToHashSet(comparer));
        if (parsed.Rows.Count == 0)
            return new ImportResultDto(parsed.TotalRows, 0, 0, parsed.Errors);

        // Var olan ürünleri TEK sorguda çek (satır başına sorgu atmamak için)
        var codes = parsed.Rows.Select(r => r.Code).ToList();
        var existing = await db.Products.Where(p => codes.Contains(p.Code)).ToDictionaryAsync(p => p.Code, ct);

        int added = 0, updated = 0;
        foreach (var row in parsed.Rows)
        {
            if (!existing.TryGetValue(row.Code, out var product))
            {
                product = new Product { Code = row.Code, StockQuantity = 0, IsActive = true };
                db.Products.Add(product);
                added++;
            }
            else
            {
                updated++;
            }

            product.Name = row.Name;
            product.CategoryId = categories[row.CategoryName];
            product.Brand = row.Brand;
            product.PurchasePrice = row.PurchasePrice;
            product.SalePrice = row.SalePrice;
            product.CriticalStockLevel = row.CriticalStockLevel;
        }

        await db.SaveChangesAsync(ct);   // hepsi tek transaction: ya hepsi kaydolur ya hiçbiri
        return new ImportResultDto(parsed.TotalRows, added, updated, parsed.Errors);
    }

    // ERP dosyası UTF-8 de olabilir, eski Türkçe Windows kodlaması (1254) da.
    // Önce katı UTF-8 deneriz; geçersiz bayt varsa 1254 kabul ederiz.
    public static string DecodeText(byte[] bytes)
    {
        try
        {
            return new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true)
                .GetString(bytes).TrimStart('﻿');
        }
        catch (DecoderFallbackException)
        {
            return Encoding.GetEncoding(1254).GetString(bytes);
        }
    }
}
