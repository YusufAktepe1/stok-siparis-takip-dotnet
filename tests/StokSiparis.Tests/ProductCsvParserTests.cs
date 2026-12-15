using StokSiparis.Core.Import;

namespace StokSiparis.Tests;

public class ProductCsvParserTests
{
    private const string Header = "Kod;Ad;Kategori;Marka;AlisFiyati;SatisFiyati;KritikStok";
    private static readonly HashSet<string> Categories =
        new(["Depolama", "Monitör"], StringComparer.OrdinalIgnoreCase);

    private static ProductParseResult Parse(params string[] lines) =>
        ProductCsvParser.Parse(string.Join("\r\n", [Header, .. lines]), Categories);

    [Fact]
    public void ValidRow_IsParsed_WithTurkishNumberFormat()
    {
        var result = Parse("ssd-1;SSD 1TB;Depolama;Nexora;1.249,90;2.999,00;10");

        Assert.Empty(result.Errors);
        var row = Assert.Single(result.Rows);
        Assert.Equal("SSD-1", row.Code);                // kod büyük harfe çevrilir
        Assert.Equal(1249.90m, row.PurchasePrice);      // "1.249,90" -> 1249.90
        Assert.Equal(2999m, row.SalePrice);
        Assert.Equal(10, row.CriticalStockLevel);
        Assert.Equal(2, row.LineNumber);
    }

    [Fact]
    public void DotAsDecimalSeparator_IsRejected_NotSilentlyMultiplied()
    {
        // Türkçe kültürde nokta binlik ayırıcı: kontrol olmasa 1249.90 -> 124990 olurdu!
        var result = Parse("SSD-1;SSD;Depolama;Nexora;1249.90;2999,00;10");

        Assert.Empty(result.Rows);
        var error = Assert.Single(result.Errors);
        Assert.Contains("Alış fiyatı", error.Message);
    }

    [Fact]
    public void WrongHeader_StopsWithSingleError()
    {
        var result = ProductCsvParser.Parse("Code;Name\r\nA;B", Categories);

        Assert.Equal(0, result.TotalRows);
        Assert.Equal(1, Assert.Single(result.Errors).LineNumber);
    }

    [Fact]
    public void InvalidRows_AreReported_WithLineNumbers_AndValidRowsKept()
    {
        var result = Parse(
            "A-1;Ürün A;Depolama;X;10,00;20,00;1",        // 2: geçerli
            "B-1;Ürün B;Yok Böyle;X;10,00;20,00;1",       // 3: kategori yok
            "C-1;Ürün C;Depolama;X;30,00;20,00;1",        // 4: satış < alış
            "D-1;Ürün D;Depolama;X;10,00",                // 5: eksik sütun
            "",                                           // boş satır atlanır
            "A-1;Ürün A tekrar;Depolama;X;10,00;20,00;1", // 7: tekrar eden kod
            ";İsimsiz;Depolama;X;10,00;20,00;1");         // 8: kod boş

        Assert.Equal(6, result.TotalRows);
        Assert.Single(result.Rows);
        Assert.Equal([3, 4, 5, 7, 8], result.Errors.Select(e => e.LineNumber));
    }

    [Fact]
    public void QuotedCell_CanContainSemicolon()
    {
        var result = Parse("A-1;\"Klavye; Sessiz\";Depolama;X;10,00;20,00;1");

        Assert.Equal("Klavye; Sessiz", Assert.Single(result.Rows).Name);
    }

    [Fact]
    public void QuoteInsideCell_IsPlainCharacter()
    {
        // İnç işareti: alanın ortasındaki tırnak tırnaklı alan başlatmaz
        var result = Parse("MON-32;Monitör 32\" 4K;Monitör;X;10,00;20,00;1");

        Assert.Empty(result.Errors);
        Assert.Equal("Monitör 32\" 4K", Assert.Single(result.Rows).Name);
    }

    [Fact]
    public void Utf8Bom_AtStartOfFile_IsIgnored()
    {
        var result = ProductCsvParser.Parse("﻿" + Header + "\r\nA-1;A;Depolama;X;1,00;2,00;1", Categories);

        Assert.Empty(result.Errors);
        Assert.Single(result.Rows);
    }

    [Fact]
    public void Windows1254File_IsDecodedCorrectly()
    {
        System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
        var bytes = System.Text.Encoding.GetEncoding(1254).GetBytes("Monitör;Çevre;İşlemci");

        Assert.Equal("Monitör;Çevre;İşlemci", ProductImportService.DecodeText(bytes));
    }
}
