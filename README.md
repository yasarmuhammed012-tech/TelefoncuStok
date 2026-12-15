# Telefoncu Stok Takip

Telefon ve aksesuar dükkanı için stok ve satış takip uygulaması. Masaüstü (Windows Forms) ve web (Blazor, tarayıcıda) sürümü vardır. İki sürüm de **aynı iş katmanını** kullanır.

**Ders:** Nesne Tabanlı Programlama

**Canlı demo (web):** https://yasarmuhammed012-tech.github.io/TelefoncuStok/

**Güncel sürüm:** `v0.1.0` ([değişiklikler](CHANGELOG.md))

## Teknoloji

| Alan | Seçim |
| --- | --- |
| Dil / platform | C#, .NET 10 |
| Arayüz | Windows Forms (masaüstü), Blazor WebAssembly (web) |
| Veritabanı | SQLite (masaüstü, tek dosya), bellek içi veritabanı (web demosu) |
| Veri erişimi | Entity Framework Core (migration'lar ile) |
| Test | xUnit |
| Editör | VS Code + C# Dev Kit |

## Özellikler

- **Giriş ve roller:** Yönetici ürün ekler, düzenler, siler, stok girişi yapar ve raporları görür. Satıcı ürünleri görür ve satış yapar.
- **Ürünler:** Telefon, kılıf, şarj aleti ve kulaklık. Her türün kendine özel alanları var (RAM, Watt, malzeme…). Arama Türkçe harflerde de büyük/küçük harf farkı gözetmez ("şarj" yazınca "Şarj" bulunur).
- **Satış:** Satılan adet stoktan düşer. Stoktan fazlası satılamaz. İndirim yapılabilir, ancak alış fiyatının altına yalnızca yönetici inebilir.
- **Kritik stok uyarısı:** Program açılınca, ürün kaydedilince ve satıştan sonra uyarı verilir. Kritik satırlar kırmızı görünür.
- **Raporlar:** Ciro, kâr, stok değeri, günlük ciro grafiği (web), kategori dağılımı, en çok satanlar, kritik stok listesi.

## VS Code ile çalıştırma

Gereksinim: **.NET 10 SDK** ve VS Code'da **C# Dev Kit** eklentisi (klasör açılınca VS Code önerir).

1. VS Code'da **File → Open Folder** ile bu klasörü (`TelefoncuStok`) aç.
2. **Ctrl+Shift+B** ile derle (ilk derlemede NuGet paketleri indirilir).
3. Sol taraftaki **Run and Debug** (Ctrl+Shift+D) listesinden seçip **F5**'e bas:
   - **Masaüstü (Windows Forms)**
   - **Web (Blazor, tarayıcıda)**

Terminalden de çalıştırılabilir:

```powershell
dotnet run --project src/TelefoncuStok.Desktop     # masaüstü
dotnet run --project src/TelefoncuStok.Web         # web -> http://localhost:5080
dotnet test                                        # tüm testler
```

Proje klasöründeki `kontrol.cmd` derleyip testleri çalıştırır (çıktı `kontrol.log`), `web.cmd` web sürümünü başlatır.

VS Code görevleri (**Terminal → Run Task**): `derle`, `test`, `masaustu: calistir`, `web: calistir (tarayicida acar)`, `migration ekle`.

### Demo hesaplar

| Rol | E-posta | Parola |
| --- | --- | --- |
| Yönetici | `yonetici@ornek.test` | `Demo1234` |
| Satıcı | `satici@ornek.test` | `Demo1234` |

Giriş ekranındaki **Yönetici / Satıcı** bağlantıları bilgileri kendisi doldurur.

Masaüstü veritabanı `%LOCALAPPDATA%\TelefoncuStok\stok.db` dosyasında tutulur. Silinirse program bir sonraki açılışta demo verilerle yeniden oluşturur. Web sürümünde veriler yalnızca tarayıcı sekmesinde tutulur; sayfa yenilenince demo verilere döner.

## Mimari

```
src/
  TelefoncuStok.Domain     Varlıklar: Urun (abstract) → Telefon, Aksesuar (abstract) → Kilif, SarjAleti, Kulaklik; Satis, Kullanici
  TelefoncuStok.Data       EF Core: StokDbContext, depolar (Depo<T>), migration'lar, demo veri
  TelefoncuStok.Business   İş kuralları: KimlikServisi, UrunServisi, SatisServisi, RaporServisi, Servisler
  TelefoncuStok.Desktop    Windows Forms arayüzü
  TelefoncuStok.Web        Blazor WebAssembly arayüzü
tests/
  TelefoncuStok.Tests      xUnit: birim + uçtan uca testler (SQLite ve bellek içi veritabanında)
```

Bağımlılık yönü: `Desktop / Web → Business → Data → Domain`. Arayüzler veritabanına doğrudan gitmez; tüm kurallar ve yetki kontrolleri Business katmanındadır. Ayrıntılar için [docs/mimari.md](docs/mimari.md), hangi butonun hangi kodu çalıştırdığı için [docs/kod-haritasi.md](docs/kod-haritasi.md).

## Testler

```powershell
dotnet test
```

Uçtan uca testler her senaryoyu hem SQLite (masaüstü) hem bellek içi veritabanında (web) çalıştırır. Böylece iki sürümün aynı kodla doğru çalıştığı görülür.
