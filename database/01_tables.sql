/* ============================================================
   01 - Tablolar
   Tekrar çalıştırılabilir: önce eski tabloları siler, sonra yeniden kurar.
   DİKKAT: Tablolardaki bütün veriler silinir.
   ============================================================ */
USE StokSiparisDb;
GO
-- Hesaplanan sütun (LineTotal) ve indeksler için gerekli; SSMS'te zaten açıktır
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

-- Silme sırası önemli: önce başka tabloya bağlı olanlar (FK) silinir
DROP TABLE IF EXISTS dbo.StockMovements;
DROP TABLE IF EXISTS dbo.OrderItems;
DROP TABLE IF EXISTS dbo.Orders;
DROP TABLE IF EXISTS dbo.OrderStatuses;
DROP TABLE IF EXISTS dbo.Dealers;
DROP TABLE IF EXISTS dbo.Products;
DROP TABLE IF EXISTS dbo.Categories;
GO

/* ---------- Kategoriler ---------- */
CREATE TABLE dbo.Categories (
    Id   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Categories PRIMARY KEY,
    Name NVARCHAR(100)     NOT NULL CONSTRAINT UQ_Categories_Name UNIQUE
);

/* ---------- Ürünler ---------- */
CREATE TABLE dbo.Products (
    Id                 INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Products PRIMARY KEY,
    Code               NVARCHAR(30)  NOT NULL CONSTRAINT UQ_Products_Code UNIQUE,
    Name               NVARCHAR(200) NOT NULL,
    CategoryId         INT           NOT NULL CONSTRAINT FK_Products_Categories REFERENCES dbo.Categories (Id),
    Brand              NVARCHAR(100) NOT NULL,
    -- Para her zaman DECIMAL: FLOAT yuvarlama hatası yapar
    PurchasePrice      DECIMAL(18,2) NOT NULL CONSTRAINT CK_Products_PurchasePrice CHECK (PurchasePrice >= 0),
    SalePrice          DECIMAL(18,2) NOT NULL CONSTRAINT CK_Products_SalePrice     CHECK (SalePrice >= 0),
    -- Uygulamada hata olsa bile stok eksiye düşemez (son savunma hattı)
    StockQuantity      INT           NOT NULL CONSTRAINT DF_Products_StockQuantity DEFAULT 0
                                              CONSTRAINT CK_Products_StockQuantity CHECK (StockQuantity >= 0),
    CriticalStockLevel INT           NOT NULL CONSTRAINT DF_Products_CriticalStockLevel DEFAULT 5
                                              CONSTRAINT CK_Products_CriticalStockLevel CHECK (CriticalStockLevel >= 0),
    IsActive           BIT           NOT NULL CONSTRAINT DF_Products_IsActive  DEFAULT 1,
    CreatedAt          DATETIME2(0)  NOT NULL CONSTRAINT DF_Products_CreatedAt DEFAULT SYSDATETIME(),
    -- Her güncellemede SQL Server'ın kendisinin değiştirdiği sürüm damgası.
    -- İki kişi aynı ürünü aynı anda güncellerse çakışmayı yakalamak için (EF Core'da kullanacağız)
    RowVersion         ROWVERSION    NOT NULL
);

/* ---------- Bayiler (müşteriler) ---------- */
CREATE TABLE dbo.Dealers (
    Id        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Dealers PRIMARY KEY,
    Name      NVARCHAR(200) NOT NULL,
    City      NVARCHAR(50)  NOT NULL,
    Phone     NVARCHAR(20)  NULL,
    -- Vergi no 10 hane, şahıs şirketinde TC kimlik no 11 hane; yalnızca rakam
    TaxNumber VARCHAR(11)   NOT NULL CONSTRAINT UQ_Dealers_TaxNumber UNIQUE
                                     CONSTRAINT CK_Dealers_TaxNumber
                                         CHECK (LEN(TaxNumber) IN (10, 11) AND TaxNumber NOT LIKE '%[^0-9]%'),
    IsActive  BIT           NOT NULL CONSTRAINT DF_Dealers_IsActive  DEFAULT 1,
    CreatedAt DATETIME2(0)  NOT NULL CONSTRAINT DF_Dealers_CreatedAt DEFAULT SYSDATETIME()
);

/* ---------- Sipariş durumları (sabit liste) ---------- */
CREATE TABLE dbo.OrderStatuses (
    Id   TINYINT      NOT NULL CONSTRAINT PK_OrderStatuses PRIMARY KEY,
    Name NVARCHAR(30) NOT NULL CONSTRAINT UQ_OrderStatuses_Name UNIQUE
);

INSERT INTO dbo.OrderStatuses (Id, Name) VALUES
    (1, N'Bekliyor'),
    (2, N'Hazırlanıyor'),
    (3, N'Gönderildi'),
    (4, N'İptal');

/* ---------- Siparişler ---------- */
CREATE TABLE dbo.Orders (
    Id         INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Orders PRIMARY KEY,
    DealerId   INT           NOT NULL CONSTRAINT FK_Orders_Dealers REFERENCES dbo.Dealers (Id),
    OrderDate  DATETIME2(0)  NOT NULL CONSTRAINT DF_Orders_OrderDate DEFAULT SYSDATETIME(),
    StatusId   TINYINT       NOT NULL CONSTRAINT DF_Orders_StatusId  DEFAULT 1
                                      CONSTRAINT FK_Orders_OrderStatuses REFERENCES dbo.OrderStatuses (Id),
    ShippedAt  DATETIME2(0)  NULL,
    Note       NVARCHAR(500) NULL,
    RowVersion ROWVERSION    NOT NULL,
    -- Gönderim tarihi yalnızca "Gönderildi" (3) durumundaki siparişte dolu olabilir
    CONSTRAINT CK_Orders_ShippedAt CHECK (
        (StatusId = 3 AND ShippedAt IS NOT NULL) OR (StatusId <> 3 AND ShippedAt IS NULL)
    )
);

/* ---------- Sipariş satırları ---------- */
CREATE TABLE dbo.OrderItems (
    Id        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_OrderItems PRIMARY KEY,
    -- Sipariş silinirse satırları da silinir
    OrderId   INT           NOT NULL CONSTRAINT FK_OrderItems_Orders REFERENCES dbo.Orders (Id) ON DELETE CASCADE,
    ProductId INT           NOT NULL CONSTRAINT FK_OrderItems_Products REFERENCES dbo.Products (Id),
    Quantity  INT           NOT NULL CONSTRAINT CK_OrderItems_Quantity  CHECK (Quantity > 0),
    -- Satış anındaki fiyat saklanır: ürünün fiyatı sonra değişse de eski sipariş değişmez
    UnitPrice DECIMAL(18,2) NOT NULL CONSTRAINT CK_OrderItems_UnitPrice CHECK (UnitPrice >= 0),
    -- Hesaplanan sütun: SQL Server kendisi hesaplar ve saklar
    LineTotal AS (Quantity * UnitPrice) PERSISTED,
    -- Aynı ürün bir siparişte iki ayrı satır olamaz
    CONSTRAINT UQ_OrderItems_Order_Product UNIQUE (OrderId, ProductId)
);

/* ---------- Stok hareketleri ---------- */
CREATE TABLE dbo.StockMovements (
    Id           INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_StockMovements PRIMARY KEY,
    ProductId    INT           NOT NULL CONSTRAINT FK_StockMovements_Products REFERENCES dbo.Products (Id),
    -- 1 = Giriş, 2 = Çıkış
    MovementType TINYINT       NOT NULL CONSTRAINT CK_StockMovements_MovementType CHECK (MovementType IN (1, 2)),
    Quantity     INT           NOT NULL CONSTRAINT CK_StockMovements_Quantity     CHECK (Quantity > 0),
    -- Siparişten doğan çıkışta hangi sipariş olduğu; elle girişte boş
    OrderId      INT           NULL     CONSTRAINT FK_StockMovements_Orders REFERENCES dbo.Orders (Id),
    Description  NVARCHAR(250) NULL,
    CreatedAt    DATETIME2(0)  NOT NULL CONSTRAINT DF_StockMovements_CreatedAt DEFAULT SYSDATETIME()
);
GO

/* ---------- İndeksler ----------
   SQL Server, foreign key sütunlarına kendiliğinden indeks AÇMAZ.
   JOIN'ler hızlı olsun diye elle açıyoruz. */
CREATE INDEX IX_Products_CategoryId      ON dbo.Products (CategoryId);
CREATE INDEX IX_Orders_DealerId          ON dbo.Orders (DealerId);
CREATE INDEX IX_Orders_Status_ShippedAt  ON dbo.Orders (StatusId, ShippedAt);
CREATE INDEX IX_OrderItems_ProductId     ON dbo.OrderItems (ProductId);
CREATE INDEX IX_StockMovements_ProductId ON dbo.StockMovements (ProductId);
CREATE INDEX IX_StockMovements_OrderId   ON dbo.StockMovements (OrderId);
GO
