using System.Globalization;
using System.Text.RegularExpressions;

namespace StokSiparis.Core.Import;

// ERP'den gelen ürün listesinin geçerli bir satırı
public record ProductImportRow(
    int LineNumber,
    string Code,
    string Name,
    string CategoryName,
    string Brand,
    decimal PurchasePrice,
    decimal SalePrice,
    int CriticalStockLevel);

public record ProductParseResult(int TotalRows, List<ProductImportRow> Rows, List<ImportErrorDto> Errors);

// ERP CSV dosyasını okur ve satır satır doğrular. Veritabanına dokunmaz (saf C#, test edilebilir).
//
// Beklenen biçim (ERP'nin Türkçe dışa aktarımı):
//   Kod;Ad;Kategori;Marka;AlisFiyati;SatisFiyati;KritikStok
//   SSD-NX-1TB;Nexora NX500 1TB NVMe SSD;Depolama;Nexora;2.350,00;2.999,00;10
public static partial class ProductCsvParser
{
    public static readonly string[] ExpectedHeader =
        ["Kod", "Ad", "Kategori", "Marka", "AlisFiyati", "SatisFiyati", "KritikStok"];

    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    // Türkçe sayı biçimi: "2999", "2999,90", "2.999,90" geçerli.
    // "2999.90" GEÇERSİZ: Türkçe kültürde nokta binlik ayırıcıdır, sessizce 299990 olarak okunurdu!
    [GeneratedRegex(@"^-?(\d{1,3}(\.\d{3})+|\d+)(,\d{1,2})?$")]
    private static partial Regex TurkishDecimal();

    public static ProductParseResult Parse(string content, IReadOnlySet<string> knownCategories)
    {
        var errors = new List<ImportErrorDto>();
        var rows = new List<ProductImportRow>();
        var lines = content.Replace("\r\n", "\n").Split('\n');

        // 1) Başlık satırı
        var header = SplitLine(lines[0].TrimStart('﻿')).Select(h => h.Trim()).ToArray();
        if (!header.SequenceEqual(ExpectedHeader, StringComparer.OrdinalIgnoreCase))
        {
            errors.Add(new ImportErrorDto(1,
                $"Başlık satırı hatalı. Beklenen: {string.Join(';', ExpectedHeader)}"));
            return new ProductParseResult(0, rows, errors);
        }

        var seenCodes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var totalRows = 0;

        // 2) Veri satırları
        for (var i = 1; i < lines.Length; i++)
        {
            var lineNumber = i + 1;           // kullanıcıya dosyadaki gerçek satır numarası
            if (string.IsNullOrWhiteSpace(lines[i]))
                continue;                     // boş satırları atla

            totalRows++;
            var cells = SplitLine(lines[i]).Select(c => c.Trim()).ToArray();
            var rowErrors = new List<string>();

            if (cells.Length != ExpectedHeader.Length)
            {
                errors.Add(new ImportErrorDto(lineNumber,
                    $"{ExpectedHeader.Length} sütun bekleniyordu, {cells.Length} bulundu."));
                continue;
            }

            var code = cells[0].ToUpperInvariant();
            var name = cells[1];
            var category = cells[2];
            var brand = cells[3];

            if (code.Length == 0) rowErrors.Add("Kod boş.");
            else if (code.Length > 30) rowErrors.Add("Kod 30 karakterden uzun.");

            if (name.Length == 0) rowErrors.Add("Ad boş.");
            else if (name.Length > 200) rowErrors.Add("Ad 200 karakterden uzun.");

            if (category.Length == 0) rowErrors.Add("Kategori boş.");
            else if (!knownCategories.Contains(category)) rowErrors.Add($"'{category}' adında bir kategori yok.");

            if (brand.Length == 0) rowErrors.Add("Marka boş.");
            else if (brand.Length > 100) rowErrors.Add("Marka 100 karakterden uzun.");

            var purchase = ParseMoney(cells[4], "Alış fiyatı", rowErrors);
            var sale = ParseMoney(cells[5], "Satış fiyatı", rowErrors);
            if (purchase is not null && sale is not null && sale < purchase)
                rowErrors.Add("Satış fiyatı alış fiyatından düşük.");

            if (!int.TryParse(cells[6], NumberStyles.None, Tr, out var critical))
                rowErrors.Add($"Kritik stok '{cells[6]}' geçerli bir tam sayı değil.");

            if (code.Length > 0 && seenCodes.TryGetValue(code, out var firstLine))
                rowErrors.Add($"'{code}' kodu dosyada {firstLine}. satırda da var.");

            if (rowErrors.Count > 0)
            {
                errors.Add(new ImportErrorDto(lineNumber, string.Join(" ", rowErrors)));
                continue;
            }

            seenCodes[code] = lineNumber;
            rows.Add(new ProductImportRow(lineNumber, code, name, category, brand, purchase!.Value, sale!.Value, critical));
        }

        return new ProductParseResult(totalRows, rows, errors);
    }

    private static decimal? ParseMoney(string text, string fieldName, List<string> rowErrors)
    {
        if (!TurkishDecimal().IsMatch(text) ||
            !decimal.TryParse(text, NumberStyles.Number, Tr, out var value))
        {
            rowErrors.Add($"{fieldName} '{text}' geçersiz (Türkçe biçim beklenir, ör. 1.249,90).");
            return null;
        }
        if (value < 0)
        {
            rowErrors.Add($"{fieldName} negatif olamaz.");
            return null;
        }
        return value;
    }

    // Noktalı virgülle ayırır; tırnak içindeki ";" ayırıcı sayılmaz ("" -> ")
    public static List<string> SplitLine(string line)
    {
        var cells = new List<string>();
        var current = new System.Text.StringBuilder();
        var inQuotes = false;

        for (var i = 0; i < line.Length; i++)
        {
            var ch = line[i];
            if (inQuotes)
            {
                if (ch == '"' && i + 1 < line.Length && line[i + 1] == '"') { current.Append('"'); i++; }
                else if (ch == '"') inQuotes = false;
                else current.Append(ch);
            }
            // Tırnak yalnızca alanın BAŞINDA özel anlam taşır; ortadaki tırnak (ör. 32" monitör) düz karakterdir
            else if (ch == '"' && current.Length == 0) inQuotes = true;
            else if (ch == ';') { cells.Add(current.ToString()); current.Clear(); }
            else current.Append(ch);
        }

        cells.Add(current.ToString());
        return cells;
    }
}
