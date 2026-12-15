using Microsoft.AspNetCore.Mvc;
using StokSiparis.Contracts;
using StokSiparis.Core.Exceptions;
using StokSiparis.Core.Import;

namespace StokSiparis.Api.Controllers;

// ERP entegrasyonu benzetimi: ERP'nin dışa aktardığı ürün CSV'si buraya yüklenir.
[ApiController]
[Route("api/[controller]")]
public class ImportController(ProductImportService importService) : ControllerBase
{
    private const long MaxFileSize = 5 * 1024 * 1024;   // 5 MB

    /// <summary>
    /// Ürün listesini içe aktarır. Biçim: Kod;Ad;Kategori;Marka;AlisFiyati;SatisFiyati;KritikStok
    /// Geçerli satırlar eklenir/güncellenir, hatalı satırlar sonuçta listelenir.
    /// </summary>
    [HttpPost("products")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxFileSize)]
    public async Task<ImportResultDto> ImportProducts(IFormFile file, CancellationToken ct)
    {
        if (file.Length == 0)
            throw new BusinessRuleException("Dosya boş.");
        if (!Path.GetExtension(file.FileName).Equals(".csv", StringComparison.OrdinalIgnoreCase))
            throw new BusinessRuleException("Yalnızca .csv dosyası yüklenebilir.");

        using var memory = new MemoryStream();
        await file.CopyToAsync(memory, ct);
        return await importService.ImportAsync(memory.ToArray(), ct);
    }
}
