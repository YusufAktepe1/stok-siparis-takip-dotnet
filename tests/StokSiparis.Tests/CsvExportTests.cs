using StokSiparis.Core.Csv;

namespace StokSiparis.Tests;

public class CsvExportTests
{
    private record Row(string Name, decimal Price, DateTime Date);

    private static string Export(params Row[] rows) =>
        CsvExport.ToCsv(rows,
            new CsvColumn<Row>("Ad", r => r.Name),
            new CsvColumn<Row>("Fiyat", r => r.Price),
            new CsvColumn<Row>("Tarih", r => r.Date));

    [Fact]
    public void UsesSemicolon_AndTurkishDecimalComma()
    {
        var csv = Export(new Row("SSD", 1249.9m, new DateTime(2026, 12, 15, 9, 5, 0)));

        Assert.Equal("Ad;Fiyat;Tarih\r\nSSD;1249,90;15.12.2026 09:05\r\n", csv);
    }

    [Fact]
    public void ValueWithSemicolonOrQuote_IsQuoted()
    {
        var csv = Export(new Row("Klavye; \"Sessiz\"", 1m, DateTime.MinValue));

        Assert.Contains("\"Klavye; \"\"Sessiz\"\"\"", csv);
    }

    [Fact]
    public void FormulaLikeText_IsNeutralized_AgainstCsvInjection()
    {
        // Excel "=" ile başlayan hücreyi formül olarak çalıştırır; başına ' konunca düz metin olur
        Assert.Equal("'=SUM(A1:A9)", CsvExport.Escape("=SUM(A1:A9)"));
        Assert.Equal("'+90 555", CsvExport.Escape("+90 555"));
        Assert.Equal("Normal metin", CsvExport.Escape("Normal metin"));
    }

    [Fact]
    public void Bytes_StartWithUtf8Bom_ForExcel()
    {
        var bytes = CsvExport.ToCsvBytes([new Row("Çay", 1m, DateTime.MinValue)],
            new CsvColumn<Row>("Ad", r => r.Name));

        Assert.Equal([0xEF, 0xBB, 0xBF], bytes.Take(3));
    }
}
