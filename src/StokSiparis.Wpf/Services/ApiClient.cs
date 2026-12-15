using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace StokSiparis.Wpf.Services;

// Web API ile konuşan tek sınıf. ViewModel'ler HTTP ayrıntısını bilmez, bu sınıfın metotlarını çağırır.
// HttpClient uygulama boyunca TEK örnek olarak kullanılır (her istekte "new HttpClient()" bağlantıları tüketir).
public class ApiClient(HttpClient http)
{
    // API ile aynı JSON ayarları: camelCase alan adları, enum'lar ad olarak ("Shipped")
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public string BaseAddress => http.BaseAddress?.ToString() ?? string.Empty;

    // ---------- Ürünler ----------
    public Task<List<CategoryDto>> GetCategoriesAsync() => GetAsync<List<CategoryDto>>("api/categories");

    public Task<List<ProductDto>> GetProductsAsync(string? search, bool includeInactive) =>
        GetAsync<List<ProductDto>>($"api/products?search={Uri.EscapeDataString(search ?? "")}&includeInactive={includeInactive}");

    public Task<ProductDto> CreateProductAsync(ProductSaveRequest request) =>
        SendAsync<ProductDto>(HttpMethod.Post, "api/products", request);

    public Task<ProductDto> UpdateProductAsync(int id, ProductSaveRequest request) =>
        SendAsync<ProductDto>(HttpMethod.Put, $"api/products/{id}", request);

    public Task DeleteProductAsync(int id) => SendAsync(HttpMethod.Delete, $"api/products/{id}");

    public Task<ProductDto> AddStockAsync(int id, StockEntryRequest request) =>
        SendAsync<ProductDto>(HttpMethod.Post, $"api/products/{id}/stock-entries", request);

    public Task<List<StockMovementDto>> GetMovementsAsync(int id) =>
        GetAsync<List<StockMovementDto>>($"api/products/{id}/movements");

    // ---------- Bayiler ----------
    public Task<List<DealerDto>> GetDealersAsync(string? search, bool includeInactive) =>
        GetAsync<List<DealerDto>>($"api/dealers?search={Uri.EscapeDataString(search ?? "")}&includeInactive={includeInactive}");

    public Task<DealerDto> CreateDealerAsync(DealerSaveRequest request) =>
        SendAsync<DealerDto>(HttpMethod.Post, "api/dealers", request);

    public Task<DealerDto> UpdateDealerAsync(int id, DealerSaveRequest request) =>
        SendAsync<DealerDto>(HttpMethod.Put, $"api/dealers/{id}", request);

    public Task DeleteDealerAsync(int id) => SendAsync(HttpMethod.Delete, $"api/dealers/{id}");

    // ---------- Siparişler ----------
    public Task<List<OrderListItemDto>> GetOrdersAsync(OrderStatus? status) =>
        GetAsync<List<OrderListItemDto>>(status is null ? "api/orders" : $"api/orders?status={status}");

    public Task<OrderDto> GetOrderAsync(int id) => GetAsync<OrderDto>($"api/orders/{id}");

    public Task<OrderDto> CreateOrderAsync(CreateOrderRequest request) =>
        SendAsync<OrderDto>(HttpMethod.Post, "api/orders", request);

    public Task<OrderDto> ChangeOrderStatusAsync(int id, OrderStatus status) =>
        SendAsync<OrderDto>(HttpMethod.Put, $"api/orders/{id}/status", new ChangeOrderStatusRequest { Status = status });

    public Task DeleteOrderAsync(int id) => SendAsync(HttpMethod.Delete, $"api/orders/{id}");

    // ---------- Raporlar ----------
    public Task<List<CriticalStockDto>> GetCriticalStockAsync() =>
        GetAsync<List<CriticalStockDto>>("api/reports/critical-stock");

    public Task<List<MonthlySalesDto>> GetMonthlySalesAsync(int year) =>
        GetAsync<List<MonthlySalesDto>>($"api/reports/monthly-sales?year={year}");

    public Task<List<TopProductDto>> GetTopProductsAsync(int year) =>
        GetAsync<List<TopProductDto>>($"api/reports/top-products?year={year}&take=10");

    public Task<List<DealerRevenueDto>> GetDealerRevenueAsync(int year) =>
        GetAsync<List<DealerRevenueDto>>($"api/reports/dealer-revenue?year={year}");

    // Rapor CSV'si: "critical-stock", "monthly-sales?year=2026" gibi
    public async Task<byte[]> DownloadReportCsvAsync(string reportPathWithQuery)
    {
        var parts = reportPathWithQuery.Split('?', 2);
        var url = $"api/reports/{parts[0]}/csv" + (parts.Length > 1 ? "?" + parts[1] : "");
        using var response = await http.GetAsync(url);
        await EnsureSuccessAsync(response);
        return await response.Content.ReadAsByteArrayAsync();
    }

    // ---------- ERP içe aktarma ----------
    public async Task<ImportResultDto> ImportProductsAsync(string filePath)
    {
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(await File.ReadAllBytesAsync(filePath));
        file.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
        form.Add(file, "file", Path.GetFileName(filePath));

        using var response = await http.PostAsync("api/import/products", form);
        return await ReadAsync<ImportResultDto>(response);
    }

    // ---------- Ortak yardımcılar ----------
    private async Task<T> GetAsync<T>(string url)
    {
        using var response = await http.GetAsync(url);
        return await ReadAsync<T>(response);
    }

    private async Task<T> SendAsync<T>(HttpMethod method, string url, object? body = null)
    {
        using var response = await SendRawAsync(method, url, body);
        return await ReadAsync<T>(response);
    }

    private async Task SendAsync(HttpMethod method, string url, object? body = null)
    {
        using var response = await SendRawAsync(method, url, body);
        await EnsureSuccessAsync(response);
    }

    private Task<HttpResponseMessage> SendRawAsync(HttpMethod method, string url, object? body)
    {
        var request = new HttpRequestMessage(method, url);
        if (body is not null)
            request.Content = JsonContent.Create(body, body.GetType(), options: Json);
        return http.SendAsync(request);
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        await EnsureSuccessAsync(response);
        return (await response.Content.ReadFromJsonAsync<T>(Json))!;
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode)
            throw await ApiException.FromResponseAsync(response);
    }
}
