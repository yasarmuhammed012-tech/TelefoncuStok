# Değişiklikler

Sürüm numaraları [semantic versioning](https://semver.org/lang/tr/) kurallarına uyar. Numara `Directory.Build.props` dosyasındaki `<Version>` alanından gelir ve iki arayüzde de görünür.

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
