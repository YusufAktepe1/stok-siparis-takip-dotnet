/* ============================================================
   02 - View'lar ve stored procedure'ler
   CREATE OR ALTER: varsa günceller, yoksa oluşturur (tekrar çalıştırılabilir)
   ============================================================ */
USE StokSiparisDb;
GO
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

/* ---------- Kritik stoktaki ürünler ----------
   Stok, kritik seviyenin altına inmiş ya da ona eşit olan aktif ürünler. */
CREATE OR ALTER VIEW dbo.vw_CriticalStock
AS
SELECT
    p.Id,
    p.Code,
    p.Name,
    c.Name                                AS CategoryName,
    p.Brand,
    p.StockQuantity,
    p.CriticalStockLevel,
    p.CriticalStockLevel - p.StockQuantity AS MissingQuantity  -- kritik seviyeye ulaşmak için gereken adet
FROM dbo.Products   AS p
JOIN dbo.Categories AS c ON c.Id = p.CategoryId
WHERE p.IsActive = 1
  AND p.StockQuantity <= p.CriticalStockLevel;
GO

/* ---------- Sipariş özeti ----------
   Her siparişin bayisi, durumu, satır sayısı ve toplam tutarı tek satırda. */
CREATE OR ALTER VIEW dbo.vw_OrderSummary
AS
SELECT
    o.Id                         AS OrderId,
    o.OrderDate,
    o.ShippedAt,
    d.Id                         AS DealerId,
    d.Name                       AS DealerName,
    d.City,
    o.StatusId,
    s.Name                       AS StatusName,
    COUNT(oi.Id)                 AS LineCount,
    ISNULL(SUM(oi.Quantity), 0)  AS TotalQuantity,
    ISNULL(SUM(oi.LineTotal), 0) AS TotalAmount
FROM dbo.Orders           AS o
JOIN dbo.Dealers          AS d  ON d.Id = o.DealerId
JOIN dbo.OrderStatuses    AS s  ON s.Id = o.StatusId
LEFT JOIN dbo.OrderItems  AS oi ON oi.OrderId = o.Id   -- satırı olmayan sipariş de listede kalsın
GROUP BY o.Id, o.OrderDate, o.ShippedAt, d.Id, d.Name, d.City, o.StatusId, s.Name;
GO

/* ---------- Aylık satış raporu ----------
   Kullanım: EXEC dbo.sp_MonthlySalesReport @Year = 2026;
   Satış, sipariş "Gönderildi" olduğu ay sayılır. */
CREATE OR ALTER PROCEDURE dbo.sp_MonthlySalesReport
    @Year INT
AS
BEGIN
    SET NOCOUNT ON;  -- "x satır etkilendi" mesajlarını kapatır

    -- YEAR(ShippedAt) = @Year yazmak yerine tarih aralığı kullanıyoruz:
    -- sütuna fonksiyon uygulanırsa SQL Server indeksi kullanamaz.
    DECLARE @Start DATE = DATEFROMPARTS(@Year, 1, 1);
    DECLARE @End   DATE = DATEFROMPARTS(@Year + 1, 1, 1);

    SELECT
        MONTH(o.ShippedAt)  AS [Month],
        COUNT(DISTINCT o.Id) AS OrderCount,
        SUM(oi.Quantity)     AS TotalQuantity,
        SUM(oi.LineTotal)    AS TotalAmount
    FROM dbo.Orders     AS o
    JOIN dbo.OrderItems AS oi ON oi.OrderId = o.Id
    WHERE o.StatusId = 3            -- 3 = Gönderildi
      AND o.ShippedAt >= @Start
      AND o.ShippedAt <  @End
    GROUP BY MONTH(o.ShippedAt)
    ORDER BY [Month];
END;
GO
