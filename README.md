# Stok ve Sipariş Takip Sistemi

[![Testler](https://github.com/YusufAktepe1/stok-siparis-takip-dotnet/actions/workflows/test.yml/badge.svg)](https://github.com/YusufAktepe1/stok-siparis-takip-dotnet/actions/workflows/test.yml)

Bilgisayar donanımı dağıtan bir firma için küçük bir kurum içi **stok ve sipariş takip** uygulaması.
Bayilerden gelen siparişleri kaydeder, sipariş gönderildiğinde stoğu kendiliğinden düşürür, kritik stoğa
inen ürünleri gösterir, satış raporlarını Excel'e (CSV) aktarır ve bir ERP sisteminden gelen ürün listesini içe alır.

![Ürünler ekranı](docs/screenshots/01-urunler.png)

## Projenin amacı

Bu proje, gerçek bir iş sürecini baştan sona yazarak C# / .NET öğrenmek ve iş başvurularında göstermek için hazırlandı.
Bir ERP'nin küçük bir parçasında karşılaşılan temel konuları içerir:

- **Katmanlı mimari:** veritabanı → iş kuralları → Web API → masaüstü arayüz
- **İş kuralları:** sipariş durum geçişleri, stok yetmiyorsa gönderimin engellenmesi, stok hareket kaydı
- **Veri bütünlüğü:** yabancı anahtarlar, CHECK kısıtları, eşzamanlı düzenleme kontrolü (RowVersion)
- **Raporlama:** SQL view, stored procedure ve LINQ ile raporlar, CSV dışa aktarma
- **Entegrasyon:** ERP'den gelen CSV dosyasını doğrulayıp içe aktarma, hatalı satırları raporlama

> [!NOTE]
> **Projedeki ve ekran görüntülerindeki bütün veriler sahtedir.** Bayi adları, telefon numaraları,
> vergi numaraları, ürünler, markalar, fiyatlar ve siparişler deneme amacıyla uydurulmuştur
> (`database/03_seed_data.sql`). Gerçek bir kişi veya firmayla ilgisi yoktur; olası bir isim
> veya numara benzerliği tesadüftür.

## Özellikler

| Ekran | Yapılabilenler |
|---|---|
| **Ürünler** | Arama, ekleme, düzenleme, silme (kullanılmış ürün silinemez), stok girişi, stok hareket geçmişi. Kritik stoktaki ürünler sarı görünür. |
| **Bayiler** | Arama, ekleme, düzenleme, silme (siparişi olan bayi silinemez), vergi no tekillik kontrolü. |
| **Yeni Sipariş** | Bayi ve ürün seçip satır ekleme; fiyat sunucuda ürünün satış fiyatından alınır. Stoğu yetmeyen satır kırmızı uyarı verir. |
| **Siparişler** | Durum filtresi, sipariş detayı, durum değiştirme: *Bekliyor → Hazırlanıyor → Gönderildi / İptal*. **Gönderildi** yapılınca stok düşer; stok yetmiyorsa hangi üründe ne kadar eksik olduğu söylenir ve hiçbir şey değişmez. |
| **Raporlar** | Kritik stok (SQL view), aylık satış (stored procedure), en çok satan 10 ürün ve bayi bazında ciro (LINQ). Her rapor CSV olarak kaydedilebilir. |
| **ERP İçe Aktarma** | ERP'nin verdiği CSV dosyasından ürün ekleme/güncelleme. Geçerli satırlar alınır, hatalı satırlar satır numarası ve sebebiyle listelenir. |

## Ekran görüntüleri

*Görüntülerdeki firma, ürün, telefon ve tutar bilgileri sahte örnek verilerdir.*

| | |
|---|---|
| ![Yeni sipariş](docs/screenshots/03-yeni-siparis.png) **Yeni sipariş:** stoğu yetmeyen satır kırmızı | ![Stok yetersiz](docs/screenshots/04b-stok-yetersiz.png) **Gönderim engellendi:** eksik ürünler tek tek yazılır |
| ![Raporlar](docs/screenshots/05-raporlar.png) **Raporlar** ve CSV dışa aktarma | ![ERP içe aktarma](docs/screenshots/06-erp-ice-aktarma.png) **ERP içe aktarma:** 4 eklendi, 2 güncellendi, 7 hatalı satır |
| ![Siparişler](docs/screenshots/04-siparisler.png) **Siparişler** ve sipariş detayı | ![Bayiler](docs/screenshots/02-bayiler.png) **Bayiler** |

## Kullanılan teknolojiler

| Katman | Teknoloji |
|---|---|
| Dil / platform | C# 14, .NET 10 (LTS) |
| Veritabanı | Microsoft SQL Server 2019 Express — tablolar, yabancı anahtarlar, CHECK kısıtları, hesaplanan sütun, 2 view, 1 stored procedure |
| Veri erişimi | Entity Framework Core 10 (Fluent API eşlemeleri, view ve stored procedure okuma, iyimser eşzamanlılık) |
| Web API | ASP.NET Core Web API — CRUD, doğrulama (DataAnnotations), merkezi hata yönetimi (ProblemDetails), OpenAPI + Swagger arayüzü |
| Masaüstü | WPF, MVVM (CommunityToolkit.Mvvm) |
| Test | xUnit (iş kuralları, CSV okuma/yazma) ve UI Automation ile arayüz akış testi |

Kullanılan bütün araçlar ve paketler ücretsizdir.

## Mimari

```mermaid
flowchart LR
    WPF["WPF masaüstü<br/>(MVVM)"] -- "HTTP / JSON" --> API["ASP.NET Core<br/>Web API"]
    API --> CORE["Core<br/>iş kuralları + EF Core"]
    CORE --> DB[("SQL Server<br/>StokSiparisDb")]
    WPF -.-|ortak DTO'lar| CONTRACTS["Contracts"]
    API -.- CONTRACTS
```

```
src/StokSiparis.Contracts → API ile WPF'in ortak kullandığı veri sınıfları (DTO) ve enum'lar
src/StokSiparis.Core      → Varlıklar ve iş kuralları, EF Core DbContext, servisler, CSV okuma/yazma
src/StokSiparis.Api       → ASP.NET Core Web API (controller'lar, hata yönetimi, Swagger)
src/StokSiparis.Wpf       → WPF masaüstü uygulaması (Views, ViewModels, API istemcisi)
tests/StokSiparis.Tests   → xUnit birim testleri
database/                 → Veritabanı betikleri ve kurulum betiği (kur.ps1)
samples/                  → Örnek ERP CSV dosyası (bilerek hatalı satırlar içerir)
docs/                     → Ekran görüntüleri ve arayüz akış testi
```

İş kuralları (ör. "stok yetmiyorsa sipariş gönderilemez") veritabanından ve arayüzden bağımsız, saf C# sınıflarındadır
(`Order.ChangeStatus`, `Product.AddStock`). Bu sayede veritabanı olmadan birim testleriyle doğrulanabilir.
Aynı kurallar veritabanında da kısıtlarla korunur (ör. stok eksiye düşemez).

## Veritabanı şeması

```mermaid
erDiagram
    Categories ||--o{ Products : "kategori"
    Products ||--o{ OrderItems : "satılan ürün"
    Products ||--o{ StockMovements : "hareket"
    Dealers ||--o{ Orders : "sipariş veren"
    OrderStatuses ||--o{ Orders : "durum"
    Orders ||--|{ OrderItems : "satırlar"
    Orders |o--o{ StockMovements : "sevkiyat çıkışı"

    Categories {
        int Id PK
        nvarchar Name UK
    }
    Products {
        int Id PK
        nvarchar Code UK
        nvarchar Name
        int CategoryId FK
        nvarchar Brand
        decimal PurchasePrice
        decimal SalePrice
        int StockQuantity "CHECK >= 0"
        int CriticalStockLevel
        bit IsActive
        datetime2 CreatedAt
        rowversion RowVersion
    }
    Dealers {
        int Id PK
        nvarchar Name
        nvarchar City
        nvarchar Phone
        varchar TaxNumber UK "10-11 hane"
        bit IsActive
        datetime2 CreatedAt
    }
    OrderStatuses {
        tinyint Id PK
        nvarchar Name UK
    }
    Orders {
        int Id PK
        int DealerId FK
        datetime2 OrderDate
        tinyint StatusId FK
        datetime2 ShippedAt
        nvarchar Note
        rowversion RowVersion
    }
    OrderItems {
        int Id PK
        int OrderId FK
        int ProductId FK
        int Quantity
        decimal UnitPrice
        decimal LineTotal "hesaplanan"
    }
    StockMovements {
        int Id PK
        int ProductId FK
        tinyint MovementType "1 Giriş, 2 Çıkış"
        int Quantity
        int OrderId FK
        nvarchar Description
        datetime2 CreatedAt
    }
```

- **View'ler:** `vw_CriticalStock` (kritik seviyenin altındaki ürünler ve eksik miktar), `vw_OrderSummary` (sipariş başına bayi, satır sayısı, toplam tutar)
- **Stored procedure:** `sp_MonthlySalesReport @Year` (gönderilmiş siparişlerden aylık satış özeti)
- **Sipariş durumları:** 1 Bekliyor, 2 Hazırlanıyor, 3 Gönderildi, 4 İptal

## Nasıl çalıştırılır

### Gerekenler (hepsi ücretsiz)

- Windows 10/11
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- SQL Server Express (`.\SQLEXPRESS` adıyla) ve `sqlcmd` (SQL Server ile birlikte gelir)
- İsteğe bağlı: Visual Studio 2026 Community, SQL Server Management Studio

### 1. Veritabanını kur

Depo klasöründe PowerShell açıp:

```powershell
powershell -ExecutionPolicy Bypass -File .\database\kur.ps1
```

Betik veritabanını oluşturur, tabloları, view'leri, stored procedure'ü ve örnek verileri yükler.
Tekrar çalıştırılabilir; her seferinde veritabanını baştan kurar. Farklı bir SQL Server için: `-Server "SUNUCU\ORNEK"`.
(Bu durumda `src/StokSiparis.Api/appsettings.json` içindeki bağlantı cümlesini de değiştirin.)

### 2. Web API'yi başlat

```powershell
dotnet run --project src/StokSiparis.Api
```

API `http://localhost:5080` adresinde çalışır. Swagger arayüzü: <http://localhost:5080/swagger>
Örnek istekler `src/StokSiparis.Api/StokSiparis.Api.http` dosyasındadır (Visual Studio'da doğrudan çalıştırılabilir).

### 3. Masaüstü uygulamasını başlat

API açıkken ikinci bir PowerShell penceresinde:

```powershell
dotnet run --project src/StokSiparis.Wpf
```

Visual Studio'da: çözüme sağ tık → *Başlangıç Projelerini Yapılandır* → *Birden çok başlangıç projesi* → Api ve Wpf için *Başlat*.

### 4. Testler

```powershell
dotnet test
```

29 birim testi: sipariş oluşturma ve gönderme kuralları, stok girişi, CSV okuma (Türkçe sayı biçimi, tırnaklı alanlar,
Windows-1254 karakter kodlaması) ve CSV yazma (Excel uyumu, CSV formül enjeksiyonuna karşı koruma).

Arayüz akış testi (API açıkken; veritabanını değiştirir, sonra `kur.ps1` ile sıfırlayın):

```powershell
powershell -ExecutionPolicy Bypass -File .\docs\ui-akis-testi.ps1
```

## Deneme senaryoları

Örnek veride bazı durumlar bilerek hazırlandı:

- **Sipariş #17** stokta olandan fazla ürün istiyor. *Gönder* denince "stok yetersiz" uyarısı gelir ve stok değişmez.
  Ürünler ekranından ilgili ürünlere stok girişi yapınca sipariş gönderilebilir.
- **Sipariş #16** (Hazırlanıyor) ve **#18** (Bekliyor) gönderilebilir; gönderilince stok düşer ve stok hareketlerinde görünür.
- **5 ürün** kritik stok seviyesinin altında; Ürünler ekranında sarı, Raporlar'da listede görünür.
- **`samples/erp-urun-aktarim.csv`**: 4 yeni ürün, 2 güncelleme ve 7 farklı türde hatalı satır içerir
  (noktalı ondalık, bilinmeyen kategori, boş kod, satış < alış, eksik sütun, tekrar eden kod, sayı olmayan değer).

## API uç noktaları (özet)

| Metot | Adres | Açıklama |
|---|---|---|
| GET / POST | `/api/products` | Ürün listesi (arama, kategori filtresi) / yeni ürün |
| GET / PUT / DELETE | `/api/products/{id}` | Ürün detayı / güncelleme / silme |
| POST | `/api/products/{id}/stock-entries` | Stok girişi |
| GET | `/api/products/{id}/movements` | Stok hareketleri |
| GET | `/api/categories` | Kategoriler |
| GET / POST / PUT / DELETE | `/api/dealers` | Bayi işlemleri |
| GET / POST | `/api/orders` | Sipariş listesi (durum, bayi filtresi) / yeni sipariş |
| GET / DELETE | `/api/orders/{id}` | Sipariş detayı / silme |
| PUT | `/api/orders/{id}/status` | Durum değiştirme (gönderimde stok düşer) |
| GET | `/api/reports/critical-stock`, `/monthly-sales`, `/top-products`, `/dealer-revenue` | Raporlar (sonuna `/csv` eklenirse CSV dosyası) |
| POST | `/api/import/products` | ERP CSV içe aktarma (multipart dosya) |

Hatalar standart **ProblemDetails** biçiminde ve Türkçe mesajla döner: 400 (doğrulama / iş kuralı), 404 (bulunamadı),
409 (stok yetersiz, tekrar eden kayıt, başka kullanıcının değiştirdiği kayıt).

## Nasıl geliştirildi?

Bu proje, yapay zekâ destekli geliştirmenin (Claude Code) nasıl yönetilebileceğini denediğim ilk C# projem.
Başladığımda C# ve .NET ile hiç çalışmamıştım; Python ve SQL biliyordum.

### İş bölümü

| Ben | Yapay zekâ (Claude Code) |
|---|---|
| Projeyi seçtim ve şartnameyi yazdım: varlıklar, iş kuralları, raporlar, ERP benzetimi, katmanlar, test beklentisi ([şartname](docs/sartname.md)) | Şartnameyi adımlara böldü, kodu ve SQL betiklerini yazdı |
| Çalışma kurallarını koydum: her aşama ayrı commit, yalnız ücretsiz araçlar, uydurma ama gerçekçi veri | Her aşamada derledi, testleri çalıştırdı, API'yi ve arayüzü gerçekten çalıştırarak denedi |
| Sonucu kontrol ettim; ekran görüntüsündeki dosya yolunun bulanıklaştırılmasını (ve Git geçmişinden silinmesini) ve verilerin sahte olduğunun README'ye yazılmasını istedim | İstenen düzeltmeleri yaptı |

### Aşamalar

Geliştirme aşama aşama ilerledi ve her aşama ayrı bir commit oldu:

1. **Veritabanı:** tablolar, yabancı anahtarlar, CHECK kısıtları, iki view, aylık satış stored procedure'ü, örnek veri
2. **EF Core:** veritabanı öncelikli eşleme, view ve stored procedure okuma, `RowVersion` ile çakışma kontrolü
3. **İş kuralları ve testler:** sipariş oluşturma, durum geçişleri, gönderimde stok düşme (ilk 17 xUnit testi)
4. **Web API:** CRUD, doğrulama, ProblemDetails ile hata yönetimi, Swagger (26 uç nokta isteği gerçek API'de denendi)
5. **Raporlar ve ERP içe aktarma:** CSV dışa aktarma, hatalı satırları raporlayan CSV içe aktarma
6. **WPF masaüstü uygulaması:** MVVM ile altı ekran
7. **Uçtan uca arayüz testi:** uygulamayı kullanıcı gibi kullanan otomatik akış testi ve ekran görüntüleri
8. **README**

### Doğrulamanın yakaladığı hatalar

Yapay zekânın yazdığı kod ilk seferde kusursuz değildi; aşağıdakiler derleme, test ve gerçek çalıştırma sırasında
ortaya çıktı ve düzeltildi:

- WPF projesinde eksik `using` yönergeleri yüzünden derleme hataları.
- Rapor ekranında tutarların İngilizce biçimde (`760,484.50`) görünmesi; WPF'te metin içindeki `Run` öğeleri Türkçe
  bölge ayarını almıyordu. Hata, ekran görüntüleri kontrol edilirken fark edildi.
- Otomatik arayüz testinin "Gönder" onay penceresini yakalayamaması; test betiği düzeltildi.

### Sonuç

- 29 birim testi (GitHub Actions ile her değişiklikte çalışır)
- Uçtan uca arayüz testi: sipariş oluşturma, stok yetersizse gönderimin engellenmesi, ERP içe aktarma
- Şartnamedeki her madde karşılandı

---

Bu projeyi C# öğrenmek için, yapay zekâ destekli geliştirme araçlarıyla (Claude Code) adım adım geliştirdim.
