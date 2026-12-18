# Değişiklikler

Sürüm numaraları [semantic versioning](https://semver.org/lang/tr/) kurallarına uyar. Numara `Directory.Build.props` dosyasındaki `<Version>` alanından gelir ve iki arayüzde de görünür.

## [0.5.0] - 2026-12-16

### Eklendi
- Pazaryeri düzeninde yeni mağaza: üst şerit, büyük arama çubuğu, Favorilerim ve Sepetim sayaçları, kategori / marka / dükkan menüsü ve sütunlu alt bilgi.
- Ana sayfa (vitrin): 3 slaytlı kampanya bandı, kategori kutuları, "Çok satanlar", "En yeni iPhone'lar", "Kılıf dünyası", "Şarj ve ses" şeritleri ve dükkan kartları.
- Ürün detay sayfası: büyük görsel, satıcı dükkan, stok durumu, adet seçici, sepete ekle, favori, özellik tablosu, uyumlu ürünler (telefon ↔ kılıf) ve aynı dükkandan benzer ürünler (`UrunServisi.Detay`).
- Çok biçimli özellik tablosu: `Urun.Ozellikler()` her alt sınıfta ezilir (Telefon hafıza / RAM / renk, Kılıf malzeme, Şarj aleti güç, Kulaklık bağlantı).
- Favoriler (`Favoriler` sınıfı ve Favorilerim sayfası), ürün kartında kalp düğmesi.
- Vitrindeki "Çok satan" rozeti ve şeridi (`RaporServisi.VitrinCokSatanlar`; satış adedi dışarı verilmez).
- Dükkana göre gruplanmış sepet, adım çubuğu (Sepet → Teslimat ve ödeme → Sipariş onayı), yapışkan sipariş özeti.
- Tasarım sistemi: mağaza stilleri `css/magaza.css` dosyasında, renk / boşluk / köşe / gölge belirteçleriyle. CSS dosyaları parmak izli (eski tasarım önbellekten gelmez).
- `MagazaTestleri`; kod haritasına KH-16.

## [0.4.0] - 2026-12-15

### Eklendi
- Çalışan ürün listesinde gelişmiş filtreler: marka, stok durumu (stokta / kritik / tükenen), fiyat aralığı ve sıralama (en çok satan, kâr yüzdesi, fiyat, stok). Web ve masaüstü.
- Kârlılık görünümü: her ürünün geliş (alış) fiyatı, birim kârı, kâr yüzdesi (`Urun.KarYuzdesi`, satış fiyatı üzerinden) ve son 30 günde satılan adet (`RaporServisi.UrunPerformanslari`). Web'de özet kartları, "En çok satanlar" ve "En yüksek kâr yüzdesi" listeleri.
- Yeni müşteri vitrini: büyük arama kutusu ve hızlı kategoriler, sol filtre paneli (dükkan, kategori, marka, fiyat aralığı, yalnızca stokta olanlar), sıralama, etkin filtre etiketleri, yeni ürün kartları, "Daha fazla göster" ve sepete ekleme bildirimi. Telefonda filtre paneli açılır kapanır.
- `FiltreVeKarlilikTestleri`; kod haritasına KH-14 ve KH-15.

### Değişti
- Satıcı da geliş fiyatını ve kârı görür (önceden yalnızca yönetici). Müşteri vitrininde bu bilgiler yine gösterilmez.

## [0.3.1] - 2026-12-15

### Eklendi
- Deniz GSM'de her iPhone modeli için 3 farklı kılıf (toplam 69). 8 çeşit var: MagSafe silikon, şeffaf, mermer desenli, karbon fiber, deri, cüzdanlı kapaklı, darbe emici, simli. Her birinin kendi çizimi var. Dükkanın toplam 96 ürünü var.

## [0.3.0] - 2026-12-15

### Eklendi
- Pazaryeri: birden fazla dükkan (`Dukkan`). Mevcut dükkan **Telefoncu Merkez** adını aldı; yanına **Deniz GSM** eklendi (6 ürün, geçmiş satışlar, kendi yönetici ve satıcı hesabı).
- Vitrinde her ürünün dükkanı görünür ve dükkana göre süzülebilir.
- Sepette birden fazla dükkanın ürünü varsa sipariş her dükkan için ayrı oluşturulur; her dükkan kendi siparişini hazırlar.
- Deniz GSM kataloğu: iPhone 11'den 18 Pro Max'e kadar her nesilde düz, Pro ve Pro Max (23 telefon; düz iPhone 18 henüz çıkmadı) ve her telefona uyumlu bir kılıf. Dükkanın toplam 50 ürünü var.
- Ürün görselleri (`Urun.Gorsel`): vitrinde telefon fotoğrafları (Wikimedia Commons, özgür lisanslı) ve kılıf çizimleri (proje için çizildi). Mağazanın altında **Görsel kaynakları** sayfası yazar, lisans ve kaynak bağlantısını gösterir.
- `kontrol.cmd` eksik fotoğrafları `docs/gorsel-listesi.txt` dosyasındaki adreslerden indirir.
- `DukkanlarVeGorseller` migration'ı; dükkan ayrımı ve görsel testleri.

### Değişti
- Dükkan çalışanları yalnızca kendi dükkanının ürünlerini, satışlarını, siparişlerini ve raporlarını görür. Başka dükkanın kaydını okuma, değiştirme, silme ve satma girişimleri iş katmanında reddedilir.
- Eski veritabanındaki ürünler, satışlar ve çalışanlar Telefoncu Merkez'e bağlanır.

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
