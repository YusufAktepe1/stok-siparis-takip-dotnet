using Microsoft.AspNetCore.Mvc;
using StokSiparis.Contracts;
using StokSiparis.Core.Services;

namespace StokSiparis.Api.Controllers;

// [ApiController]: gelen JSON'u doğrular, kurala uymayanı otomatik 400 ile geri çevirir.
// [Route]: adres şablonu -> api/products
// Controller "ince" tutulur: sadece HTTP ile servis arasında köprü kurar, iş kuralı yazmaz.
[ApiController]
[Route("api/[controller]")]
public class ProductsController(ProductService products) : ControllerBase
{
    /// <summary>Ürünleri listeler. search: kod, ad, marka veya kategoride arar.</summary>
    [HttpGet]
    public Task<List<ProductDto>> GetAll(string? search, int? categoryId, bool includeInactive = false,
                                         CancellationToken ct = default) =>
        products.GetAllAsync(search, categoryId, includeInactive, ct);

    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<ProductDto> GetById(int id, CancellationToken ct) =>
        products.GetByIdAsync(id, ct);

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProductDto>> Create(ProductSaveRequest request, CancellationToken ct)
    {
        var created = await products.CreateAsync(request, ct);
        // 201 Created + yeni kaydın adresi (Location başlığı)
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<ProductDto> Update(int id, ProductSaveRequest request, CancellationToken ct) =>
        products.UpdateAsync(id, request, ct);

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await products.DeleteAsync(id, ct);
        return NoContent();
    }

    /// <summary>Stok girişi yapar (stok yalnızca bu yolla artar, hareket kaydı oluşur).</summary>
    [HttpPost("{id:int}/stock-entries")]
    public Task<ProductDto> AddStock(int id, StockEntryRequest request, CancellationToken ct) =>
        products.AddStockAsync(id, request, ct);

    [HttpGet("{id:int}/movements")]
    public Task<List<StockMovementDto>> GetMovements(int id, CancellationToken ct) =>
        products.GetMovementsAsync(id, ct);
}

[ApiController]
[Route("api/[controller]")]
public class CategoriesController(ProductService products) : ControllerBase
{
    [HttpGet]
    public Task<List<CategoryDto>> GetAll(CancellationToken ct) => products.GetCategoriesAsync(ct);
}
