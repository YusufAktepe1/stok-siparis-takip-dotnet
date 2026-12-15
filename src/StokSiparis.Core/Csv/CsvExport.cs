using System.Globalization;
using System.Text;

namespace StokSiparis.Core.Csv;

// Bir CSV sütunu: başlığı ve satırdan değeri nasıl alacağı
public record CsvColumn<T>(string Header, Func<T, object?> Value);

// Excel'de doğrudan açılabilen CSV üretir.
// Türkçe Excel için: ayırıcı ";" (çünkü virgül ondalık ayırıcı), sayılar "1249,90",
// dosya başında UTF-8 BOM (yoksa Excel Türkçe karakterleri bozar).
public static class CsvExport
{
    // Kültürü AÇIKÇA veriyoruz: sunucunun dil ayarı ne olursa olsun çıktı aynı olsun
    public static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("tr-TR");
    public const char Separator = ';';

    public static byte[] ToCsvBytes<T>(IEnumerable<T> rows, params CsvColumn<T>[] columns)
    {
        var text = ToCsv(rows, columns);
        var encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
        return [.. encoding.GetPreamble(), .. encoding.GetBytes(text)];
    }

    public static string ToCsv<T>(IEnumerable<T> rows, params CsvColumn<T>[] columns)
    {
        var sb = new StringBuilder();
        sb.Append(string.Join(Separator, columns.Select(c => Escape(c.Header)))).Append("\r\n");

        foreach (var row in rows)
            sb.Append(string.Join(Separator, columns.Select(c => Format(c.Value(row))))).Append("\r\n");

        return sb.ToString();
    }

    private static string Format(object? value) => value switch
    {
        null => string.Empty,
        decimal d => d.ToString("0.00", Culture),          // binlik ayırıcı yok: Excel sayı olarak tanısın
        double d => d.ToString("0.00", Culture),
        DateTime t => t.ToString("dd.MM.yyyy HH:mm", Culture),
        bool b => b ? "Evet" : "Hayır",
        IFormattable f => f.ToString(null, Culture),
        _ => Escape(value.ToString() ?? string.Empty)
    };

    public static string Escape(string value)
    {
        // "CSV injection": = + - @ ile başlayan hücreyi Excel FORMÜL olarak çalıştırır.
        // Kötü niyetli bir ürün adı (ör. =HYPERLINK(...)) buna yol açmasın diye başına ' koyuyoruz.
        if (value.Length > 0 && "=+-@".Contains(value[0]))
            value = "'" + value;

        // Ayırıcı, tırnak veya satır sonu içeren değer tırnak içine alınır, içteki tırnak ikilenir
        if (value.IndexOfAny([Separator, '"', '\r', '\n']) >= 0)
            value = "\"" + value.Replace("\"", "\"\"") + "\"";

        return value;
    }
}
