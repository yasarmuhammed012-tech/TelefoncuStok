# Değişiklikler

Sürüm numaraları [semantic versioning](https://semver.org/lang/tr/) kurallarına uyar. Numara `Directory.Build.props` dosyasındaki `<Version>` alanından gelir ve iki arayüzde de görünür.

## [0.2.0] - 2026-12-15

### Eklendi
- Müşteri mağazası (web): giriş yapmadan gezilebilen vitrin, arama ve kategori filtresi.
- Müşteri kaydı (üye ol) ve müşteri rolü; demo hesap `musteri@ornek.test`.
- Sepet (`Sepet` sınıfı): adet stoğu geçemez, aynı ürün tek satırda toplanır.
- Demo kart ödemesi: Luhn, son kullanma ve CVC denetimi; gerçek ödeme alınmaz, kartın yalnızca son 4 hanesi saklanır.
- Siparişler: sipariş, kalemleri, satış kayıtları ve stok düşümü tek işlemde yazılır; online satışlar raporlarda görünür.
- Sipariş durumları (Alındı → Hazırlanıyor → Kargoda → Teslim edildi) ve iptal (stok geri eklenir, satış raporlardan düşer).
- Siparişlerim (müşteri) ve Siparişler (dükkan; web ve masaüstü) ekranları.
- `MusteriSiparisleri` migration'ı; yeni testler (sepet, ödeme, kayıt, sipariş, iptal, yetki).

### Değişti
- Ürün listesi, satış ve kritik stok ekranları yalnızca dükkan çalışanlarına açık; müşteriler vitrini (`Katalog`) kullanır.
- Masaüstü uygulaması müşteri hesabıyla açılmaz (müşteriler web mağazasını kullanır).

## [0.1.0] - 2026-12-14

### Eklendi
- Katmanlı çözüm: Domain, Data, Business, Desktop (Windows Forms), Web (Blazor WebAssembly), Tests.
- Ürün hiyerarşisi: `Urun` (soyut) → `Telefon`, `Aksesuar` (soyut) → `Kilif`, `SarjAleti`, `Kulaklik`. EF Core ile tek tabloda saklanır (TPH).
- Giriş ve roller (Yönetici, Satıcı); parolalar PBKDF2 ile özetlenir.
- Ürün ekleme, düzenleme, silme, stok girişi; Türkçe harf duyarsız arama ve kategori filtresi.
- Satış: stok düşümü ve satış kaydı tek işlemde; yetersiz stok ve maliyet altı satış kuralları.
- Kritik stok uyarısı (olay / event ile).
- Raporlar: ciro, kâr, stok değeri, günlük ciro, kategori dağılımı, en çok satanlar.
- xUnit testleri; uçtan uca testler SQLite ve bellek içi veritabanında.
- VS Code görevleri ve çalıştırma ayarları, GitHub Pages yayın iş akışı.
