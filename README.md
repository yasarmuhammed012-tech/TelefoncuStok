# Telefoncu Stok Takip

Telefon ve aksesuar dükkanları için stok, satış ve online sipariş uygulaması. Birden fazla dükkan aynı sitede satış yapabilir (pazaryeri). Masaüstü (Windows Forms) ve web (Blazor, tarayıcıda) sürümü vardır. İki sürüm de **aynı iş katmanını** kullanır.

**Ders:** Nesne Tabanlı Programlama

**Canlı demo (web):** https://yasarmuhammed012-tech.github.io/TelefoncuStok/

**Güncel sürüm:** `v0.3.0` ([değişiklikler](CHANGELOG.md))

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

- **Dükkanlar (pazaryeri):** Telefoncu Merkez ve Deniz GSM. Her dükkanın çalışanı yalnızca kendi ürünlerini, satışlarını, siparişlerini ve raporlarını görür. Müşteri tüm dükkanlardan alışveriş yapar; sepetteki ürünler dükkan başına ayrı siparişe bölünür.
- **Deniz GSM iPhone kataloğu:** iPhone 11'den 18 Pro Max'e kadar düz, Pro ve Pro Max modeller ve her birine 3 farklı kılıf (8 çeşit), vitrinde görselleriyle.
- **Kârlılık ve filtreler (çalışan):** Ürünler sayfasında geliş fiyatı, birim kâr, kâr yüzdesi ve son 30 günde satılan adet; marka, stok durumu, fiyat aralığı ve en çok satan / kâr yüzdesi sıralaması.
- **Müşteri mağazası (pazaryeri düzeni):** Arama çubuğu ve kategori menüsü, kampanya bandı ve ürün şeritleri, filtreli ürün listesi, ürün detay sayfası (uyumlu kılıflar), favoriler, dükkana göre gruplanmış sepet ve adım adım ödeme.
- **Giriş ve roller:** Yönetici ürün ekler, düzenler, siler, stok girişi yapar ve raporları görür. Satıcı dükkanda satış yapar. Müşteri web mağazasından sipariş verir.
- **Müşteri mağazası (web):** Herkes vitrini gezebilir; sepete ekleyip üye olarak ya da giriş yaparak sipariş verir, siparişlerini takip eder ve hazırlanmadan iptal edebilir. Ödeme **demodur**: kart formu denetlenir ama para çekilmez (test kartı `4242 4242 4242 4242`).
- **Siparişler (dükkan):** Gelen siparişler web ve masaüstünde listelenir; Alındı → Hazırlanıyor → Kargoda → Teslim edildi diye ilerletilir. İptalde stok geri eklenir.
- **Ürünler:** Telefon, kılıf, şarj aleti ve kulaklık. Her türün kendine özel alanları var (RAM, Watt, malzeme…). Arama Türkçe harflerde de büyük/küçük harf farkı gözetmez ("şarj" yazınca "Şarj" bulunur).
- **Satış (dükkan içi):** Satılan adet stoktan düşer. Stoktan fazlası satılamaz. İndirim yapılabilir, ancak alış fiyatının altına yalnızca yönetici inebilir.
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

| Dükkan | Rol | E-posta | Parola |
| --- | --- | --- | --- |
| Telefoncu Merkez | Yönetici | `yonetici@ornek.test` | `Demo1234` |
| Telefoncu Merkez | Satıcı | `satici@ornek.test` | `Demo1234` |
| Deniz GSM | Yönetici | `deniz.yonetici@ornek.test` | `Demo1234` |
| Deniz GSM | Satıcı | `deniz.satici@ornek.test` | `Demo1234` |
| — | Müşteri | `musteri@ornek.test` | `Demo1234` |

Giriş ekranındaki demo hesap düğmeleri bilgileri kendisi doldurur. Müşteri hesabı yalnızca web mağazasında kullanılır; mağazadan yeni üye de olunabilir.

Masaüstü veritabanı `%LOCALAPPDATA%\TelefoncuStok\stok.db` dosyasında tutulur. Silinirse program bir sonraki açılışta demo verilerle yeniden oluşturur. Web sürümünde veriler yalnızca tarayıcı sekmesinde tutulur; sayfa yenilenince demo verilere döner.

## Mimari

```
src/
  TelefoncuStok.Domain     Varlıklar: Dukkan, Urun (abstract) → Telefon, Aksesuar (abstract) → Kilif, SarjAleti, Kulaklik; Satis, Kullanici, Sepet, Siparis
  TelefoncuStok.Data       EF Core: StokDbContext, depolar (Depo<T>), migration'lar, demo veri
  TelefoncuStok.Business   İş kuralları: KimlikServisi, UrunServisi, SatisServisi, SiparisServisi, DemoOdeme, RaporServisi, Servisler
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

## Görsel kaynakları

Telefon fotoğrafları [Wikimedia Commons](https://commons.wikimedia.org/)'taki özgür lisanslı eserlerdir (CC BY-SA 4.0, CC BY 2.0 ve CC0). Her fotoğrafın yazarı, lisansı ve kaynak sayfası `src/TelefoncuStok.Data/GorselKaynaklari.cs` dosyasında ve sitedeki **Görsel kaynakları** sayfasında yazılıdır. Fotoğraflar Commons'un 500 piksellik kopyalarıdır, başka değişiklik yapılmamıştır. Kılıf çizimleri (`kilif-iphone-*.svg`; iPhone 17 silikon kılıf hariç) bu proje için hazırlanmıştır. Apple ve iPhone, Apple Inc.'in ticari markalarıdır; projenin Apple ile bağlantısı yoktur.
