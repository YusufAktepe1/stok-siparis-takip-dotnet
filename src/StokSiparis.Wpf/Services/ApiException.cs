using System.Net.Http;
using System.Text.Json;

namespace StokSiparis.Wpf.Services;

// API'nin döndürdüğü hata (ProblemDetails JSON'u) okunur ve kullanıcıya gösterilecek mesaja çevrilir.
public class ApiException(int statusCode, string message) : Exception(message)
{
    public int StatusCode { get; } = statusCode;

    public static async Task<ApiException> FromResponseAsync(HttpResponseMessage response)
    {
        var status = (int)response.StatusCode;
        var body = await response.Content.ReadAsStringAsync();

        try
        {
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;

            // Doğrulama hataları: { "errors": { "Code": ["Ürün kodu zorunludur."], ... } }
            if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
            {
                var messages = errors.EnumerateObject()
                    .SelectMany(e => e.Value.EnumerateArray().Select(v => v.GetString()))
                    .Where(m => !string.IsNullOrWhiteSpace(m));
                return new ApiException(status, string.Join(Environment.NewLine, messages));
            }

            // İş kuralı / bulunamadı / çakışma: { "title": "...", "detail": "..." }
            if (root.TryGetProperty("detail", out var detail) && detail.GetString() is { Length: > 0 } text)
                return new ApiException(status, text);

            if (root.TryGetProperty("title", out var title) && title.GetString() is { Length: > 0 } titleText)
                return new ApiException(status, titleText);
        }
        catch (JsonException)
        {
            // Gövde JSON değil: aşağıdaki genel mesaj kullanılır
        }

        return new ApiException(status, $"API isteği başarısız oldu (HTTP {status}).");
    }
}
