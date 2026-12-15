# Şartname

Projeye başlarken yapay zekâya (Claude Code) verdiğim istek. Kişisel bilgiler ve birkaç ayrıntı çıkarıldı; proje, mimari ve çalışma kuralları özgün metinden.

---

## Proje: Stok ve Sipariş Takip Sistemi

Bilgisayar donanımı dağıtıcısı için küçük bir kurum içi uygulama.

* **Ürünler:** kod, ad, kategori, marka, alış/satış fiyatı, stok miktarı, kritik stok seviyesi.
* **Bayiler (müşteriler):** ad, şehir, telefon, vergi no.
* **Siparişler:** bayi, tarih, durum (Bekliyor / Hazırlanıyor / Gönderildi / İptal), sipariş satırları (ürün, adet, fiyat).
* **Stok hareketleri:** giriş/çıkış kaydı; sipariş "Gönderildi" olunca stok otomatik düşsün, stok yetmiyorsa engellensin.
* **Raporlar:** kritik stoktaki ürünler, aylık satış toplamı, en çok satan 10 ürün, bayi bazında ciro. Excel (CSV) dışa aktarma.
* **ERP entegrasyon benzetimi:** "ERP'den gelmiş" gibi bir CSV dosyasından ürün listesini içe aktarma; hatalı satırları raporlama.

## Mimari

1. **SQL Server veritabanı:** tablolar, ilişkiler (foreign key), en az bir view ve bir stored procedure (ör. aylık satış
   raporu). Tabloları önce düz SQL ile oluşturalım, sonra Entity Framework Core ile bağlayalım; ikisinin farkını anlat.
2. **ASP.NET Core Web API:** ürün, bayi ve sipariş için CRUD uç noktaları, doğrulama, hata yönetimi, Swagger.
3. **WPF masaüstü uygulaması:** API'yi kullanan ekranlar (ürün listesi + arama, sipariş oluşturma, raporlar). MVVM
   düzenini basit tutarak öğret.
4. **Testler:** iş kuralları için birkaç xUnit testi (ör. stok yetersizse sipariş gönderilemez).

## Nasıl çalışacağız

* Projeyi küçük adımlara böl ve önce bütün adımların listesini göster. Her adımda: ne yapacağız, neden, hangi C#
  kavramını öğreniyorum.
* Python bildiğim için yeni kavramları Python'daki karşılığıyla karşılaştır (sınıflar, tipler, async/await,
  LINQ ~ list comprehension vb.).
* Ara sıra bana kısa bir soru sor ("bu satır ne işe yarıyor?") ki gerçekten anladığımı kontrol et.
* Her adımın sonunda mülakatta sorulabilecek 2-3 soruyu ve kısa cevaplarını yaz.
* Yalnızca ücretsiz araçlar (Visual Studio Community, .NET SDK, SQL Server Express, Git).
* Git kullan: her anlamlı adımda Türkçe, açıklayıcı bir commit mesajıyla commit at.

## GitHub

* README Türkçe olsun: projenin amacı, kullanılan teknolojiler, ekran görüntüleri, nasıl çalıştırılır, veritabanı şeması.
* README'nin sonuna dürüst bir not: "Bu projeyi C# öğrenmek için, yapay zekâ destekli geliştirme araçlarıyla
  (Claude Code) adım adım geliştirdim."
* Veriler uydurma ama gerçekçi olsun; gerçek şirket ya da kişi bilgisi kullanma.

İlk olarak: kurulumları kontrol edelim ve bütün adımların listesini çıkar. Hemen kod yazmaya başlama.
