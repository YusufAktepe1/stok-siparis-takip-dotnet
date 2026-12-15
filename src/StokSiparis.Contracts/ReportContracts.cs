namespace StokSiparis.Contracts;

public record CriticalStockDto(
    int Id,
    string Code,
    string Name,
    string CategoryName,
    string Brand,
    int StockQuantity,
    int CriticalStockLevel,
    int MissingQuantity);

public record MonthlySalesDto(int Month, int OrderCount, int TotalQuantity, decimal TotalAmount);

public record TopProductDto(int ProductId, string Code, string Name, int TotalQuantity, decimal TotalAmount);

public record DealerRevenueDto(int DealerId, string DealerName, string City, int OrderCount, decimal TotalAmount);

// ERP içe aktarma sonucu
public record ImportErrorDto(int LineNumber, string Message);

public record ImportResultDto(int TotalRows, int Added, int Updated, List<ImportErrorDto> Errors);
