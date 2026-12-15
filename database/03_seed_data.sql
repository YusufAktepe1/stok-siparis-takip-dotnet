/* ============================================================
   03 - Örnek veriler
   01_tables.sql'den hemen sonra, boş tablolara çalıştırılır.
   Bütün marka, firma, telefon ve vergi numaraları UYDURMADIR.
   ============================================================ */
USE StokSiparisDb;
GO
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;

/* ---------- Kategoriler ---------- */
INSERT INTO dbo.Categories (Name) VALUES
    (N'Depolama'),
    (N'Bellek (RAM)'),
    (N'İşlemci'),
    (N'Ekran Kartı'),
    (N'Monitör'),
    (N'Çevre Birimleri'),
    (N'Ağ Ürünleri'),
    (N'Güç Kaynağı');

/* ---------- Ürünler ----------
   Kategori adıyla eşleştirerek ekliyoruz; böylece Id ezberlemek gerekmiyor.
   StockQuantity = bugünkü stok (gönderilen siparişler düşülmüş hâli). */
INSERT INTO dbo.Products (Code, Name, CategoryId, Brand, PurchasePrice, SalePrice, StockQuantity, CriticalStockLevel)
SELECT v.Code, v.Name, c.Id, v.Brand, v.PurchasePrice, v.SalePrice, v.StockQuantity, v.CriticalStockLevel
FROM (VALUES
    (N'SSD-NX-500',  N'Nexora NX500 500GB NVMe SSD',          N'Depolama',        N'Nexora',    1450.00,  1899.00,  42, 10),
    (N'SSD-NX-1TB',  N'Nexora NX500 1TB NVMe SSD',            N'Depolama',        N'Nexora',    2350.00,  2999.00,   8, 10),
    (N'HDD-VT-2TB',  N'Voltrix 2TB 7200rpm HDD',              N'Depolama',        N'Voltrix',   1650.00,  2149.00,  15,  5),
    (N'RAM-CR-8D4',  N'Corelia 8GB DDR4 3200MHz',             N'Bellek (RAM)',    N'Corelia',    520.00,   749.00,   0, 10),
    (N'RAM-CR-16D5', N'Corelia 16GB DDR5 5600MHz',            N'Bellek (RAM)',    N'Corelia',   1300.00,  1749.00,  60, 15),
    (N'RAM-CR-32D5', N'Corelia 32GB (2x16) DDR5 6000MHz',     N'Bellek (RAM)',    N'Corelia',   2600.00,  3399.00,   4,  8),
    (N'CPU-MV-M5',   N'Mavikor M5 6 Çekirdek İşlemci',        N'İşlemci',         N'Mavikor',   4800.00,  5999.00,  12,  5),
    (N'CPU-MV-M7',   N'Mavikor M7 8 Çekirdek İşlemci',        N'İşlemci',         N'Mavikor',   7900.00,  9799.00,   6,  5),
    (N'GPU-PX-P60',  N'Pixelon P60 8GB Ekran Kartı',          N'Ekran Kartı',     N'Pixelon',  11500.00, 13999.00,   3,  4),
    (N'GPU-PX-P70',  N'Pixelon P70 12GB Ekran Kartı',         N'Ekran Kartı',     N'Pixelon',  18900.00, 22999.00,   5,  3),
    (N'MON-PX-24',   N'Pixelon 24" 165Hz IPS Monitör',        N'Monitör',         N'Pixelon',   3900.00,  4899.00,  20,  5),
    (N'MON-PX-27',   N'Pixelon 27" 2K 144Hz Monitör',         N'Monitör',         N'Pixelon',   6200.00,  7699.00,   9,  4),
    (N'KBD-VT-MK',   N'Voltrix Mekanik Klavye TR Q',          N'Çevre Birimleri', N'Voltrix',    850.00,  1199.00,  35, 10),
    (N'MSE-VT-WL',   N'Voltrix Kablosuz Mouse',               N'Çevre Birimleri', N'Voltrix',    240.00,   349.50,  80, 20),
    (N'HS-VT-71',    N'Voltrix 7.1 Oyuncu Kulaklığı',         N'Çevre Birimleri', N'Voltrix',    690.00,   949.00,  18,  6),
    (N'NET-LK-AX3',  N'Linkora AX3000 Wi-Fi 6 Router',        N'Ağ Ürünleri',     N'Linkora',   1750.00,  2299.00,  14,  5),
    (N'NET-LK-SW8',  N'Linkora 8 Port Gigabit Switch',        N'Ağ Ürünleri',     N'Linkora',    480.00,   649.00,   2,  5),
    (N'NET-LK-CAT6', N'Linkora Cat6 Ethernet Kablosu 3m',     N'Ağ Ürünleri',     N'Linkora',     45.00,    79.90, 250, 50),
    (N'PSU-VT-750',  N'Voltrix 750W 80+ Gold Güç Kaynağı',    N'Güç Kaynağı',     N'Voltrix',   2100.00,  2749.00,  11,  4)
) AS v (Code, Name, CategoryName, Brand, PurchasePrice, SalePrice, StockQuantity, CriticalStockLevel)
JOIN dbo.Categories AS c ON c.Name = v.CategoryName;

/* ---------- Bayiler ---------- */
INSERT INTO dbo.Dealers (Name, City, Phone, TaxNumber) VALUES
    (N'Kuzey Bilgisayar Ltd. Şti.',  N'İstanbul', N'0212 555 01 01', '9990000001'),
    (N'Ege Donanım Ticaret A.Ş.',    N'İzmir',    N'0232 555 01 02', '9990000002'),
    (N'Başkent Teknoloji Ltd. Şti.', N'Ankara',   N'0312 555 01 03', '9990000003'),
    (N'Çukurova PC Sistemleri',      N'Adana',    N'0322 555 01 04', '9990000004'),
    (N'Karadeniz Bilişim',           N'Trabzon',  N'0462 555 01 05', '9990000005'),
    (N'Marmara Sistem Çözümleri',    N'Bursa',    N'0224 555 01 06', '9990000006'),
    (N'Toros Elektronik',            N'Mersin',   N'0324 555 01 07', '9990000007'),
    (N'Kapadokya Bilgisayar',        N'Nevşehir', N'0384 555 01 08', '9990000008');

/* ---------- Siparişler ----------
   Sipariş numaralarını satırlarla eşleştirebilmek için Id'leri elle veriyoruz.
   Durum: 1 Bekliyor, 2 Hazırlanıyor, 3 Gönderildi, 4 İptal */
SET IDENTITY_INSERT dbo.Orders ON;

INSERT INTO dbo.Orders (Id, DealerId, OrderDate, StatusId, ShippedAt)
SELECT v.Id, d.Id, v.OrderDate, v.StatusId, v.ShippedAt
FROM (VALUES
    ( 1, '9990000001', '2026-07-03 10:15', 3, '2026-07-05 14:30'),
    ( 2, '9990000002', '2026-07-10 09:40', 3, '2026-07-12 11:00'),
    ( 3, '9990000003', '2026-07-21 15:05', 3, '2026-07-23 10:20'),
    ( 4, '9990000004', '2026-08-02 11:30', 3, '2026-08-04 16:45'),
    ( 5, '9990000001', '2026-08-14 13:10', 3, '2026-08-16 09:30'),
    ( 6, '9990000005', '2026-08-25 10:00', 4, NULL),
    ( 7, '9990000006', '2026-09-05 14:20', 3, '2026-09-08 12:00'),
    ( 8, '9990000003', '2026-09-18 09:15', 3, '2026-09-19 17:10'),
    ( 9, '9990000007', '2026-09-29 16:40', 3, '2026-10-01 10:05'),
    (10, '9990000002', '2026-10-07 10:50', 3, '2026-10-09 15:30'),
    (11, '9990000008', '2026-10-20 12:25', 3, '2026-10-22 11:15'),
    (12, '9990000001', '2026-11-03 09:05', 3, '2026-11-05 13:40'),
    (13, '9990000004', '2026-11-15 14:55', 3, '2026-11-17 10:10'),
    (14, '9990000006', '2026-11-27 11:45', 3, '2026-11-28 16:20'),
    (15, '9990000003', '2026-12-02 10:30', 3, '2026-12-04 14:00'),
    (16, '9990000005', '2026-12-08 13:35', 2, NULL),
    (17, '9990000002', '2026-12-11 09:50', 1, NULL),
    (18, '9990000007', '2026-12-14 15:15', 1, NULL)
) AS v (Id, TaxNumber, OrderDate, StatusId, ShippedAt)
JOIN dbo.Dealers AS d ON d.TaxNumber = v.TaxNumber;

SET IDENTITY_INSERT dbo.Orders OFF;

/* ---------- Sipariş satırları ----------
   Birim fiyat, ürünün satış fiyatından alınır.
   Not: 17 numaralı siparişte stoktan fazla ürün isteniyor (ekran kartı 5, stok 3).
   Bu sipariş "gönderilemez" kuralını test etmek için bilerek böyle. */
INSERT INTO dbo.OrderItems (OrderId, ProductId, Quantity, UnitPrice)
SELECT v.OrderId, p.Id, v.Quantity, p.SalePrice
FROM (VALUES
    ( 1, N'SSD-NX-500',  10), ( 1, N'RAM-CR-16D5', 20), ( 1, N'MSE-VT-WL',   30),
    ( 2, N'CPU-MV-M5',    4), ( 2, N'GPU-PX-P60',   2), ( 2, N'PSU-VT-750',   4),
    ( 3, N'MON-PX-24',    6), ( 3, N'KBD-VT-MK',   10), ( 3, N'MSE-VT-WL',   10),
    ( 4, N'NET-LK-AX3',   5), ( 4, N'NET-LK-SW8',   6), ( 4, N'NET-LK-CAT6', 100),
    ( 5, N'SSD-NX-1TB',   8), ( 5, N'RAM-CR-32D5',  4), ( 5, N'CPU-MV-M7',    2),
    ( 6, N'GPU-PX-P70',   2), ( 6, N'MON-PX-27',    2),
    ( 7, N'RAM-CR-8D4',  15), ( 7, N'HDD-VT-2TB',   5), ( 7, N'SSD-NX-500',   6),
    ( 8, N'GPU-PX-P70',   3), ( 8, N'CPU-MV-M7',    3), ( 8, N'PSU-VT-750',   3),
    ( 9, N'HS-VT-71',     8), ( 9, N'KBD-VT-MK',    8), ( 9, N'MSE-VT-WL',   15),
    (10, N'MON-PX-27',    4), (10, N'MON-PX-24',    5),
    (11, N'SSD-NX-1TB',   6), (11, N'RAM-CR-16D5', 12), (11, N'NET-LK-CAT6',  50),
    (12, N'CPU-MV-M5',    5), (12, N'RAM-CR-16D5', 10), (12, N'SSD-NX-500',  10), (12, N'PSU-VT-750', 5),
    (13, N'GPU-PX-P60',   3), (13, N'MON-PX-24',    4),
    (14, N'RAM-CR-8D4',  10), (14, N'RAM-CR-32D5',  3), (14, N'NET-LK-SW8',   4),
    (15, N'GPU-PX-P70',   2), (15, N'CPU-MV-M7',    2), (15, N'MON-PX-27',    2), (15, N'HS-VT-71',   4),
    (16, N'SSD-NX-1TB',   5), (16, N'MSE-VT-WL',   20),
    (17, N'GPU-PX-P60',   5), (17, N'RAM-CR-32D5',  6),
    (18, N'NET-LK-CAT6', 60), (18, N'KBD-VT-MK',    5)
) AS v (OrderId, ProductCode, Quantity)
JOIN dbo.Products AS p ON p.Code = v.ProductCode;

/* ---------- Stok hareketleri ----------
   1) Gönderilen her sipariş satırı için bir ÇIKIŞ hareketi. */
INSERT INTO dbo.StockMovements (ProductId, MovementType, Quantity, OrderId, Description, CreatedAt)
SELECT oi.ProductId, 2, oi.Quantity, o.Id, CONCAT(N'Sipariş #', o.Id, N' gönderildi'), o.ShippedAt
FROM dbo.Orders     AS o
JOIN dbo.OrderItems AS oi ON oi.OrderId = o.Id
WHERE o.StatusId = 3;

/* 2) Açılış stoğu GİRİŞİ = bugünkü stok + bugüne kadar çıkan toplam.
      Böylece "girişler - çıkışlar = bugünkü stok" her ürün için tutar. */
INSERT INTO dbo.StockMovements (ProductId, MovementType, Quantity, OrderId, Description, CreatedAt)
SELECT p.Id, 1, p.StockQuantity + ISNULL(x.ShippedQuantity, 0), NULL, N'Açılış stoğu', '2026-07-01 09:00'
FROM dbo.Products AS p
LEFT JOIN (
    SELECT ProductId, SUM(Quantity) AS ShippedQuantity
    FROM dbo.StockMovements
    WHERE MovementType = 2
    GROUP BY ProductId
) AS x ON x.ProductId = p.Id
WHERE p.StockQuantity + ISNULL(x.ShippedQuantity, 0) > 0;
GO
