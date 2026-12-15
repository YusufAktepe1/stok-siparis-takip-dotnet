using Microsoft.EntityFrameworkCore;
using StokSiparis.Core.Data;
using StokSiparis.Core.Entities;
using StokSiparis.Core.Exceptions;

namespace StokSiparis.Core.Services;

// Ürün işlemleri. Controller ince kalır, asıl iş burada yapılır.
// AppDbContext ve TimeProvider dışarıdan verilir (dependency injection):
// test ederken sahte saat verebiliriz, API'de gerçek saat kullanılır.
public class ProductService(AppDbContext db, TimeProvider clock)
{
    public async Task<List<CategoryDto>> GetCategoriesAsync(CancellationToken ct = default) =>
        await db.Categories
            .AsNoTracking()                       // sadece okuyacağız: EF değişiklik takibi yapmasın (daha hızlı)
            .OrderBy(c => c.Name)
            .Select(c => new CategoryDto(c.Id, c.Name))
            .ToListAsync(ct);

    public async Task<List<ProductDto>> GetAllAsync(string? search, int? categoryId, bool includeInactive,
                                                    CancellationToken ct = default)
    {
        var query = db.Products.AsNoTracking().AsQueryable();

        if (!includeInactive)
            query = query.Where(p => p.IsActive);

        if (categoryId is not null)
            query = query.Where(p => p.CategoryId == categoryId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            // EF bunu parametreli "LIKE @p" sorgusuna çevirir: SQL injection olmaz
            query = query.Where(p => p.Code.Contains(term) || p.Name.Contains(term) ||
                                     p.Brand.Contains(term) || p.Category.Name.Contains(term));
        }

        // Select ile projeksiyon: veritabanından yalnızca gereken sütunlar gelir
        return await query
            .OrderBy(p => p.Code)
            .Select(p => new ProductDto(
                p.Id, p.Code, p.Name, p.CategoryId, p.Category.Name, p.Brand,
                p.PurchasePrice, p.SalePrice, p.StockQuantity, p.CriticalStockLevel,
                p.IsActive, p.StockQuantity <= p.CriticalStockLevel,
                Convert.ToBase64String(p.RowVersion)))
            .ToListAsync(ct);
    }

    public async Task<ProductDto> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var product = await db.Products.AsNoTracking().Include(p => p.Category)
                          .SingleOrDefaultAsync(p => p.Id == id, ct)
                      ?? throw new NotFoundException($"{id} numaralı ürün bulunamadı.");
        return product.ToDto();
    }

    public async Task<ProductDto> CreateAsync(ProductSaveRequest request, CancellationToken ct = default)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        await EnsureCategoryExistsAsync(request.CategoryId, ct);
        if (await db.Products.AnyAsync(p => p.Code == code, ct))
            throw new ConflictException($"'{code}' kodlu bir ürün zaten var.");

        var product = new Product { Code = code, StockQuantity = 0 };   // stok yalnızca giriş hareketiyle artar
        Apply(product, request);
        db.Products.Add(product);
        await db.SaveChangesAsync(ct);

        return await GetByIdAsync(product.Id, ct);
    }

    public async Task<ProductDto> UpdateAsync(int id, ProductSaveRequest request, CancellationToken ct = default)
    {
        var product = await db.Products.SingleOrDefaultAsync(p => p.Id == id, ct)
                      ?? throw new NotFoundException($"{id} numaralı ürün bulunamadı.");

        if (string.IsNullOrWhiteSpace(request.RowVersion))
            throw new BusinessRuleException("Güncelleme için RowVersion gönderilmelidir.");

        var code = request.Code.Trim().ToUpperInvariant();
        await EnsureCategoryExistsAsync(request.CategoryId, ct);
        if (await db.Products.AnyAsync(p => p.Code == code && p.Id != id, ct))
            throw new ConflictException($"'{code}' kodlu başka bir ürün var.");

        // Eşzamanlılık: "Ben bu kaydı şu sürümdeyken okudum" diyoruz.
        // Arada biri değiştirdiyse SaveChanges DbUpdateConcurrencyException fırlatır (-> 409).
        db.Entry(product).Property(p => p.RowVersion).OriginalValue = Convert.FromBase64String(request.RowVersion);

        product.Code = code;
        Apply(product, request);
        await db.SaveChangesAsync(ct);

        return await GetByIdAsync(id, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var product = await db.Products.SingleOrDefaultAsync(p => p.Id == id, ct)
                      ?? throw new NotFoundException($"{id} numaralı ürün bulunamadı.");

        var used = await db.OrderItems.AnyAsync(i => i.ProductId == id, ct) ||
                   await db.StockMovements.AnyAsync(m => m.ProductId == id, ct);
        if (used)
            throw new BusinessRuleException(
                $"'{product.Code}' siparişlerde veya stok hareketlerinde kullanılmış, silinemez. Bunun yerine pasif yapabilirsiniz.");

        db.Products.Remove(product);
        await db.SaveChangesAsync(ct);
    }

    public async Task<ProductDto> AddStockAsync(int id, StockEntryRequest request, CancellationToken ct = default)
    {
        var product = await db.Products.SingleOrDefaultAsync(p => p.Id == id, ct)
                      ?? throw new NotFoundException($"{id} numaralı ürün bulunamadı.");

        var movement = product.AddStock(request.Quantity, request.Description, clock.GetLocalNow().DateTime);
        db.StockMovements.Add(movement);
        await db.SaveChangesAsync(ct);    // stok + hareket tek işlemde (transaction) kaydedilir

        return await GetByIdAsync(id, ct);
    }

    public async Task<List<StockMovementDto>> GetMovementsAsync(int id, CancellationToken ct = default)
    {
        if (!await db.Products.AnyAsync(p => p.Id == id, ct))
            throw new NotFoundException($"{id} numaralı ürün bulunamadı.");

        return await db.StockMovements.AsNoTracking()
            .Where(m => m.ProductId == id)
            .OrderByDescending(m => m.CreatedAt).ThenByDescending(m => m.Id)
            .Select(m => new StockMovementDto(m.Id, m.CreatedAt, m.MovementType, m.Quantity, m.OrderId, m.Description))
            .ToListAsync(ct);
    }

    private async Task EnsureCategoryExistsAsync(int categoryId, CancellationToken ct)
    {
        if (!await db.Categories.AnyAsync(c => c.Id == categoryId, ct))
            throw new BusinessRuleException($"{categoryId} numaralı kategori bulunamadı.");
    }

    private static void Apply(Product product, ProductSaveRequest request)
    {
        product.Name = request.Name.Trim();
        product.CategoryId = request.CategoryId;
        product.Brand = request.Brand.Trim();
        product.PurchasePrice = request.PurchasePrice;
        product.SalePrice = request.SalePrice;
        product.CriticalStockLevel = request.CriticalStockLevel;
        product.IsActive = request.IsActive;
    }
}
