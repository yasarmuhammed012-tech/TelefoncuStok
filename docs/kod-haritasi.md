# Kod haritası: hangi kod neyi çalıştırır?

Bu belge "yeni ürünü hangi kod ekliyor?", "satışta stok nerede düşüyor?" gibi soruları cevaplamak için hazırlandı. Her işlem için bir butona basıldığı andan veritabanına yazılana kadar **çalışan kodlar sırayla** listelenir.

- **Dosya:satır** sütunu kodun yerini gösterir. Yollar `src/TelefoncuStok.` klasöründen sonrasıdır: `Business/UrunServisi.cs:178` = `src/TelefoncuStok.Business/UrunServisi.cs` dosyasının 119. satırı.
- **Çalışan kod** sütunu o satırdaki kodun kendisidir.
- VS Code'da bir satıra gitmek için **Ctrl+P** ile dosya adını yaz, sonuna `:119` ekle (örnek: `UrunServisi.cs:119`).
- Kodda `[KH-04c]` gibi etiketler var. **Ctrl+Shift+F** ile `KH-04` aratınca bir akışın geçtiği bütün yerler çıkar.

---

## İçindekiler

1. [Büyük resim: her işlem aynı sırayla akar](#1-önce-büyük-resim-her-işlem-aynı-sırayla-akar)
2. [Hızlı cevaplar (38 soru)](#2-hızlı-cevaplar)
3. Akışlar, adım adım
   - Dükkan çalışanı: [açılış](#31-program-açılışı-kh-01) · [giriş](#32-giriş-yapma-kh-01d) · [listeleme ve arama](#33-ürün-listesi-ve-arama-kh-02-kh-03) · [**yeni ürün**](#34-yeni-ürün-ekleme-kh-04-yalnızca-yönetici) · [düzenleme](#35-ürün-düzenleme-kh-05-yalnızca-yönetici) · [silme](#36-ürün-silme-kh-06-yalnızca-yönetici) · [stok girişi](#37-stok-girişi-mal-kabulü-kh-10-yalnızca-yönetici) · [**satış**](#38-satış-dükkanda-kh-07) · [kritik stok](#39-kritik-stok-uyarısı-kh-08) · [raporlar](#310-raporlar-kh-09-yalnızca-yönetici) · [filtre ve kâr yüzdesi](#316-çalışan-ürün-filtreleme-kâr-yüzdesi-ve-en-çok-satanlar-kh-14)
   - Müşteri: [üye olma](#311-müşteri-üye-olma-kh-11b) · [sepete ekleme](#312-müşteri-sepete-ekleme-kh-11a) · [**sipariş verme**](#313-müşteri-sipariş-verme-kh-11d) · [ilerletme ve iptal](#314-sipariş-ilerletme-ve-iptal-kh-11g-kh-11h) · [vitrin filtreleri](#317-müşteri-vitrin-filtreleri-kh-15) · [mağaza arayüzü](#318-mağaza-arayüzü-vitrin-ürün-detayı-favoriler-sepet-kh-16)
   - Ortak: [dükkan ayrımı](#315-dükkan-ayrımı-pazaryeri-kh-12)
4. [Hata mesajı ekrana nasıl gelir?](#4-hata-mesajı-ekrana-nasıl-gelir)
5. [Nesne tabanlı programlama kavramları nerede?](#5-nesne-tabanlı-programlama-kavramları-nerede)
6. [Etiket listesi (KH numaraları)](#6-etiket-listesi-kh-numaraları)
7. [Testler hangi kuralı sınıyor?](#7-testler-hangi-kuralı-sınıyor)
8. [Dosya rehberi: hangi dosyada hangi metot var?](#8-dosya-rehberi-hangi-dosyada-hangi-metot-var)

---

## 1. Önce büyük resim: her işlem aynı sırayla akar

```
 EKRAN (butona basılır)          Desktop/... .cs   ya da   Web/Sayfalar/... .razor
      │  servis metodunu çağırır
      ▼
 SERVİS (iş kuralları, yetki)    Business/...Servisi.cs
      │  nesneyi kullanır / değiştirir
      ▼
 NESNE (Domain sınıfları)        Domain/Urunler.cs, Siparisler.cs, Varliklar.cs
      │  depoya verir
      ▼
 DEPO (veri erişimi)             Data/Depolar.cs  →  EF Core SaveChanges()
      │
      ▼
 VERİTABANI                      Masaüstü: SQLite dosyası · Web: bellek içi
```

- **Ekran hiçbir zaman veritabanına doğrudan gitmez.** Önce servise gider, servis yetkiyi ve kuralları denetler, sonra depoya iletir.
- Masaüstü ve web **aynı servisleri** kullanır. Bu yüzden iki sürümde yalnızca 1. adım (ekran) farklıdır, sonrası ortaktır.
- Servis bir kurala takılırsa `IsKuraliHatasi` ya da `YetkisizErisimHatasi` fırlatır. Ekrandaki `Dene(...)` metodu bu hatayı yakalayıp mesaj olarak gösterir (bkz. bölüm 4).

| Katman | Klasör | Görevi |
| --- | --- | --- |
| Domain | `src/TelefoncuStok.Domain` | Sınıflar (Urun, Telefon, Kilif, Satis, Siparis, Sepet…) ve nesnenin kendi kuralları |
| Data | `src/TelefoncuStok.Data` | Veritabanı modeli (`StokDbContext`), depolar (`Depo<T>`), demo veriler |
| Business | `src/TelefoncuStok.Business` | Servisler: yetki, iş kuralları, raporlar |
| Desktop | `src/TelefoncuStok.Desktop` | Windows Forms ekranları |
| Web | `src/TelefoncuStok.Web` | Blazor ekranları (canlı site) |

---

## 2. Hızlı cevaplar

| Soru | Cevap (metot) | Dosya:satır |
| --- | --- | --- |
| Program nereden başlar? | Masaüstü `Main()`, web `Program.cs` | `Desktop/Program.cs:9`, `Web/Program.cs:10` |
| Servisleri kim oluşturur? | `Servisler` kurucusu | `Business/Servisler.cs:19` |
| Veritabanı tabloları nerede tanımlı? | `StokDbContext.OnModelCreating()` | `Data/StokDbContext.cs:16` |
| Demo ürünleri ve hesapları kim ekler? | `VeriTohumlayici.Tohumla()` | `Data/VeriTohumlayici.cs:17` |
| Giriş yapmayı kim kontrol eder? | `KimlikServisi.GirisYap()` | `Business/Oturum.cs:114` |
| Parola nasıl saklanır? | `ParolaHasleyici.Hashle()` (PBKDF2) | `Business/Oturum.cs:86` |
| **Yeni ürünü hangi kod ekler?** | `UrunServisi.Ekle()` → `Depo<T>.Ekle()` | `Business/UrunServisi.cs:178`, `Data/Depolar.cs:17` |
| Kategoriye göre doğru sınıfı kim üretir? | `UrunFabrikasi.Olustur()` | `Domain/Urunler.cs:195` |
| Ürünü kim günceller? | `UrunServisi.Guncelle()` → `UrunDeposu.Guncelle()` | `Business/UrunServisi.cs:189`, `Data/Depolar.cs:62` |
| Ürünü kim siler? | `UrunServisi.Sil()` → `Depo<T>.Sil()` | `Business/UrunServisi.cs:201`, `Data/Depolar.cs:28` |
| Stok girişini (mal kabulü) kim yapar? | `UrunServisi.StokGirisi()` → `Urun.StokEkle()` | `Business/UrunServisi.cs:210`, `Domain/Urunler.cs:95` |
| Satışı kim yapar? | `SatisServisi.SatisYap()` | `Business/SatisServisi.cs:19` |
| Satışta stok nerede düşer? | `Urun.StokDusur()` | `Domain/Urunler.cs:85` |
| Zararına fiyatı kim engeller? | `UrunServisi.KurallariDenetle()` | `Business/UrunServisi.cs:232` |
| Satıcının maliyet altı satışını kim engeller? | `SatisServisi.SatisYap()` içindeki kontrol | `Business/SatisServisi.cs:29` |
| Kritik stok uyarısını kim verir? | `KritikStokDenetle()` olayı tetikler, `AnaForm.KritikStokOlustu()` gösterir | `Business/UrunServisi.cs:226`, `Desktop/AnaForm.cs:77` |
| Bir ürün ne zaman "kritik" sayılır? | `Urun.KritikMi` (stok ≤ kritik seviye) | `Domain/Urunler.cs:70` |
| Arama nerede yapılır? | `UrunServisi.Filtrele()` | `Business/UrunServisi.cs:155` |
| Raporları kim hesaplar? | `RaporServisi.Ozet()` ve diğerleri | `Business/RaporServisi.cs:31` |
| Kim hangi işlemi yapabilir (yetki)? | `OturumYoneticisi.YoneticiGerekli()` vb. | `Business/Oturum.cs:72` |
| Bir dükkan başka dükkanın verisini neden göremez? | `OturumYoneticisi.KendiDukkani()` | `Business/Oturum.cs:45` |
| Müşteri kaydını kim yapar? | `KimlikServisi.KayitOl()` | `Business/Oturum.cs:131` |
| Sepete eklemeyi kim yapar? | `Sepet.Ekle()` | `Domain/Siparisler.cs:25` |
| Siparişi kim oluşturur? | `SiparisServisi.SiparisVer()` | `Business/SiparisServisi.cs:74` |
| Kart (demo) nerede denetlenir? | `DemoOdeme.Onayla()` | `Business/SiparisServisi.cs:19` |
| Sipariş durumunu kim ilerletir? | `SiparisServisi.Ilerlet()` → `Siparis.Ilerlet()` | `Business/SiparisServisi.cs:167`, `Domain/Siparisler.cs:111` |
| Sipariş iptalinde stok nasıl geri gelir? | `SiparisServisi.IptalEt()` → `Urun.StokEkle()` | `Business/SiparisServisi.cs:178` |
| Veritabanına yazma tek yerden mi olur? | Evet: `Depo<T>.Kaydet()` → `SaveChanges()` | `Data/Depolar.cs:39` |
| Hata mesajı ekrana nasıl gelir? | `Dene()` hatayı yakalar | `Desktop/Arayuz.cs:11`, `Web/Arayuz.cs:145` |
| **Çalışan ürünleri nasıl filtreler?** | `UrunServisi.Listele(UrunFiltresi)` | `Business/UrunServisi.cs:44` |
| **Bir üründe yüzde kaç kâr kalır?** | `Urun.KarYuzdesi` | `Domain/Urunler.cs:76` |
| **Hangi üründen kaç adet satıldı (en çok satan)?** | `RaporServisi.UrunPerformanslari()` | `Business/RaporServisi.cs:75` |
| Müşteri vitrini nasıl filtrelenir (marka, fiyat, stok)? | `UrunServisi.Katalog(KatalogFiltresi)` | `Business/UrunServisi.cs:130` |
| **Ürün detay sayfasını kim hazırlar?** | `UrunServisi.Detay()` | `Business/UrunServisi.cs:79` |
| Telefona uyumlu kılıflar nasıl bulunur? | `Detay()` içinde `UyumluModel` eşleşmesi | `Business/UrunServisi.cs:91` |
| Favorilere ekleme nerede? | `Favoriler.Degistir()` | `Domain/Siparisler.cs:66` |
| Üstteki arama ve kategori menüsü nereye gider? | `App.MagazayaGit()` | `Web/App.razor:205` |
| Ürün görseli nereden gelir? | `Urun.Gorsel` alanı, vitrinde `<img>` | `Domain/Urunler.cs:57`, `Web/Bilesenler/UrunKarti.razor:13` |

---

## 3. Akışlar, adım adım

### 3.1 Program açılışı `[KH-01]`

**Masaüstü**

| # | Dosya:satır | Çalışan kod | Ne yapar |
| --- | --- | --- | --- |
| 1 | `Desktop/Program.cs:9` | `private static void Main()` | Program buradan başlar |
| 2 | `Desktop/Program.cs:14` | `UygulamaBaslatici.Baslat(saat);` | Veritabanını hazırlar |
| 3 | `Business/Servisler.cs:69` | `db.Database.Migrate();` | SQLite dosyasını ve tabloları oluşturur (migration'lar) |
| 4 | `Business/Servisler.cs:70` | `Demo.Tohumla(db, saat);` | Demo verileri ekler |
| 5 | `Data/VeriTohumlayici.cs:17` | `public static void Tohumla(` | Dükkanlar, hesaplar, ürünler ve geçmiş satışlar (yalnızca eksikse) |
| 6 | `Desktop/Program.cs:17` | `var servisler = new Servisler(db, saat);` | Bütün servisleri kurar |
| 7 | `Business/Servisler.cs:28` | `Urunler = new UrunServisi(urunDeposu, dukkanDeposu, Oturum);` | Servislere depoları ve oturumu verir (diğer servisler de aynı yerde) |
| 8 | `Desktop/Program.cs:22` | `using var giris = new GirisForm(servisler.Kimlik, servisler.Oturum);` | Giriş ekranını açar |
| 9 | `Desktop/Program.cs:26` | `using var ana = new AnaForm(servisler);` | Giriş başarılıysa ana pencere açılır |

**Web:** `Web/Program.cs:15` bellek içi veritabanını kurar → `Web/Program.cs:19` `Demo.Tohumla(db, saat);` demo verileri ekler → `Web/Program.cs:21` `Servisler`'i oluşturur. Veriler tarayıcı belleğinde durduğu için sayfa yenilenince başa döner.

### 3.2 Giriş yapma `[KH-01d]`

| # | Dosya:satır | Çalışan kod | Ne yapar |
| --- | --- | --- | --- |
| 1a | `Desktop/GirisForm.cs:66` | `if (!Arayuz.Dene(() => kimlik.GirisYap(eposta.Text, parola.Text)))` | Masaüstü: "Giriş yap" butonu |
| 1b | `Web/Sayfalar/GirisSayfasi.razor:68` | `var basarili = Dene(() => S.Kimlik.GirisYap(_eposta, _parola));` | Web: "Giriş yap" butonu |
| 2 | `Business/Oturum.cs:114` | `public void GirisYap(string eposta, string parola)` | Ortak giriş metodu |
| 3 | `Business/Oturum.cs:119` | `var kullanici = kullanicilar.EpostaIleBul(eposta.Trim().ToLowerInvariant());` | Kullanıcıyı e-postayla bulur |
| 4 | `Business/Oturum.cs:120` | `var dogru = ParolaHasleyici.Dogrula(parola, kullanici?.ParolaHash ?? SahteOzet.Value);` | Parolayı kayıtlı özetle karşılaştırır (parola açık yazılmaz) |
| 5 | `Business/Oturum.cs:122` | `throw new IsKuraliHatasi(HataliGiris);` | Yanlışsa "E-posta veya parola hatalı." |
| 6 | `Business/Oturum.cs:125` | `oturum.Ac(kullanici.Id, kullanici.AdSoyad, kullanici.Rol, kullanici.DukkanId, dukkan?.Ad ?? "");` | Doğruysa oturumu açar: rol ve dükkan buraya yazılır |
| 7 | `Web/App.razor:274` | `public void GirisYapildi()` | Web: çalışan yönetim paneline, müşteri mağazaya gider |

### 3.3 Ürün listesi ve arama `[KH-02]` `[KH-03]`

| # | Dosya:satır | Çalışan kod | Ne yapar |
| --- | --- | --- | --- |
| 1a | `Desktop/UrunlerSekmesi.cs:54` | `_arama.TextChanged += (_, _) => Yenile();` | Masaüstü: her harf yazılınca liste yenilenir |
| 1b | `Web/Sayfalar/UrunlerSayfasi.razor:242` | `_liste = S.Rapor.UrunPerformanslari(new UrunFiltresi(` | Web: liste yenileme (filtreler ve kâr bilgisiyle, bkz. 3.16) |
| 2 | `Business/UrunServisi.cs:40` | `public List<Urun> Listele(string? arama = null, string? kategori = null) =>` | Servis |
| 3 | `Business/UrunServisi.cs:41` | `Filtrele(depo.Dukkanin(oturum.CalisanDukkani()), arama, kategori);` | Yalnızca giriş yapanın dükkanının ürünleri alınır |
| 4 | `Data/Depolar.cs:56` | `public List<Urun> Dukkanin(int dukkanId) =>` | Veritabanından o dükkanın ürünleri |
| 5 | `Business/UrunServisi.cs:155` | `private static List<Urun> Filtrele(List<Urun> urunler, string? arama, string? kategori)` | Ad, marka, uyumlu modele göre Türkçe harf duyarsız arama ve sıralama |
| 6 | `Desktop/UrunlerSekmesi.cs:119` | `if (u.KritikMi)` | Masaüstü: kritik ürün satırı kırmızı boyanır |

### 3.4 Yeni ürün ekleme `[KH-04]` (yalnızca yönetici)

**Masaüstü**

| # | Dosya:satır | Çalışan kod | Ne yapar |
| --- | --- | --- | --- |
| 1 | `Desktop/UrunlerSekmesi.cs:70` | `yeni.Click += (_, _) => YeniUrun();` | "+ Yeni ürün" butonuna basılır |
| 2 | `Desktop/UrunlerSekmesi.cs:149` | `using var form = new UrunForm(_s.Urunler, null);` | Boş ürün formu açılır (`null` = yeni ürün) |
| 3 | `Desktop/UrunForm.cs:50` | `_kategori.SelectedIndexChanged += (_, _) => AlanlariGoster();` | Kategori seçilince o türün alanları görünür (RAM, Watt, malzeme…) |
| 4 | `Desktop/UrunForm.cs:70` | `kaydet.Click += (_, _) => Kaydet();` | "Kaydet" butonu |
| 5 | `Desktop/UrunForm.cs:178` | `var urun = FormdanNesneye();` | Formdaki değerlerden nesne oluşturulur |
| 6 | `Desktop/UrunForm.cs:148` | `var u = UrunFabrikasi.Olustur((string)_kategori.SelectedItem!);` | Fabrika, kategoriye göre doğru sınıfı üretir |
| 7 | `Desktop/UrunForm.cs:180` | `_urunler.Ekle(urun);` | Servise gönderilir → **ortak adımlar** |

**Web**

| # | Dosya:satır | Çalışan kod | Ne yapar |
| --- | --- | --- | --- |
| 1 | `Web/Sayfalar/UrunlerSayfasi.razor:58` | `<button class="birincil sag" @onclick="YeniAc">+ Yeni ürün</button>` | "+ Yeni ürün" butonu |
| 2 | `Web/Sayfalar/UrunlerSayfasi.razor:270` | `_taslak = new UrunTaslagi();` | Boş taslak, form görünür |
| 3 | `Web/Sayfalar/UrunlerSayfasi.razor:121` | `@if (_taslak.Kategori == Kategoriler.Telefon)` | Kategoriye göre alanlar görünür |
| 4 | `Web/Sayfalar/UrunlerSayfasi.razor:145` | `<button class="birincil" @onclick="Kaydet">Kaydet</button>` | "Kaydet" butonu |
| 5 | `Web/Sayfalar/UrunlerSayfasi.razor:293` | `kayit = taslak.Urune();` | Taslaktan nesne oluşturulur |
| 6 | `Web/Arayuz.cs:110` | `var u = UrunFabrikasi.Olustur(Kategori);` | Fabrika, doğru sınıfı üretir |
| 7 | `Web/Sayfalar/UrunlerSayfasi.razor:295` | `S.Urunler.Ekle(kayit);` | Servise gönderilir → **ortak adımlar** |

**Ortak adımlar (iki sürüm aynı)**

| # | Dosya:satır | Çalışan kod | Ne yapar |
| --- | --- | --- | --- |
| 8 | `Domain/Urunler.cs:195` | `public static Urun Olustur(string kategori) => kategori switch` | "Telefon" → `new Telefon()`, "Kılıf" → `new Kilif()`… |
| 9 | `Business/UrunServisi.cs:178` | `public Urun Ekle(Urun urun)` | **Yeni ürünü ekleyen servis metodu** |
| 10 | `Business/UrunServisi.cs:180` | `oturum.YoneticiGerekli();` | Yönetici değilse durur: "Bu işlemi yalnızca yönetici yapabilir." |
| 11 | `Business/UrunServisi.cs:181` | `KurallariDenetle(urun);` | Kurallar denetlenir |
| 12 | `Business/UrunServisi.cs:234` | `if (urun.SatisFiyati < urun.AlisFiyati)` | Kural 1: satış fiyatı alıştan düşük olamaz |
| 13 | `Business/UrunServisi.cs:236` | `if (urun is Telefon t && (t.DepolamaGb <= 0 \|\| t.RamGb <= 0))` | Kural 2: telefonda depolama ve RAM zorunlu |
| 14 | `Business/UrunServisi.cs:182` | `urun.DukkanId = oturum.CalisanDukkani();` | Ürün, ekleyen yöneticinin dükkanına bağlanır |
| 15 | `Business/UrunServisi.cs:183` | `depo.Ekle(urun);` | Depoya verilir |
| 16 | `Data/Depolar.cs:19` | `Db.Set<T>().Add(varlik);` | EF Core'a "yeni kayıt" olarak eklenir |
| 17 | `Data/Depolar.cs:43` | `Db.SaveChanges();` | **Veritabanına yazılır (INSERT)** |
| 18 | `Business/UrunServisi.cs:184` | `KritikStokDenetle(urun);` | Stok kritikse uyarı olayı tetiklenir (bkz. 3.9) |

> Ad alanının boş olmaması gibi kurallar nesnenin kendi içindedir. `Domain/Urunler.cs` dosyasında `Ad` özelliğinin `set` bloğu boş adı reddeder (kapsülleme).

### 3.5 Ürün düzenleme `[KH-05]` (yalnızca yönetici)

| # | Dosya:satır | Çalışan kod | Ne yapar |
| --- | --- | --- | --- |
| 1a | `Desktop/UrunlerSekmesi.cs:159` | `using var form = new UrunForm(_s.Urunler, u);` | Masaüstü: "Düzenle" ya da satıra çift tık; form ürünle dolu açılır |
| 1b | `Web/Sayfalar/UrunlerSayfasi.razor:276` | `_taslak = UrunTaslagi.Olustur(u);` | Web: "Düzenle" |
| 2a | `Desktop/UrunForm.cs:182` | `_urunler.Guncelle(urun);` | Kaydet (masaüstü) |
| 2b | `Web/Sayfalar/UrunlerSayfasi.razor:297` | `S.Urunler.Guncelle(kayit);` | Kaydet (web) |
| 3 | `Business/UrunServisi.cs:189` | `public void Guncelle(Urun urun)` | Servis: yönetici mi, kurallar uygun mu |
| 4 | `Business/UrunServisi.cs:194` | `oturum.KendiDukkani(mevcut.DukkanId);` | Başka dükkanın ürünüyse reddedilir |
| 5 | `Data/Depolar.cs:62` | `public void Guncelle(Urun yeni)` | Depo |
| 6 | `Data/Depolar.cs:66` | `throw new IsKuraliHatasi("Ürünün kategorisi değiştirilemez.");` | Telefon kılıfa dönüştürülemez |
| 7 | `Data/Depolar.cs:69` | `Db.Entry(mevcut).CurrentValues.SetValues(yeni);` | Yeni değerler kayda aktarılır, sonra `Kaydet()` (UPDATE) |

### 3.6 Ürün silme `[KH-06]` (yalnızca yönetici)

| # | Dosya:satır | Çalışan kod | Ne yapar |
| --- | --- | --- | --- |
| 1a | `Desktop/UrunlerSekmesi.cs:183` | `if (cevap == DialogResult.Yes && Arayuz.Dene(() => _s.Urunler.Sil(u.Id)))` | Masaüstü: onay sorulur, "Evet" ise silinir |
| 1b | `Web/Sayfalar/UrunlerSayfasi.razor:325` | `if (!Dene(() => S.Urunler.Sil(id)))` | Web: "Sil → Evet" |
| 2 | `Business/UrunServisi.cs:201` | `public void Sil(int id)` | Yönetici mi, kendi dükkanının ürünü mü |
| 3 | `Data/Depolar.cs:30` | `Db.Set<T>().Remove(varlik);` | Kayıt silinir (DELETE). Geçmiş satışlar kalır, `UrunId` boşalır |

### 3.7 Stok girişi (mal kabulü) `[KH-10]` (yalnızca yönetici)

| # | Dosya:satır | Çalışan kod | Ne yapar |
| --- | --- | --- | --- |
| 1a | `Desktop/UrunlerSekmesi.cs:172` | `if (Arayuz.Dene(() => _s.Urunler.StokGirisi(u.Id, adet.Value)))` | Masaüstü: "Stok girişi", gelen adet sorulur |
| 1b | `Web/Sayfalar/UrunlerSayfasi.razor:313` | `if (!Dene(() => S.Urunler.StokGirisi(urun.Id, _gelenAdet)))` | Web: "Stok +" |
| 2 | `Business/UrunServisi.cs:210` | `public void StokGirisi(int id, int adet)` | Yetki ve dükkan kontrolü |
| 3 | `Domain/Urunler.cs:95` | `public void StokEkle(int adet)` | Adet 0'dan büyükse stok artar |
| 4 | `Business/UrunServisi.cs:216` | `depo.Kaydet();` | Veritabanına yazılır |

### 3.8 Satış (dükkanda) `[KH-07]`

| # | Dosya:satır | Çalışan kod | Ne yapar |
| --- | --- | --- | --- |
| 1a | `Desktop/SatisSekmesi.cs:106` | `if (!Arayuz.Dene(() => satis = _s.Satis.SatisYap(u.Id, (int)_adet.Value, ozelFiyat)))` | Masaüstü: "Satışı tamamla" |
| 1b | `Web/Sayfalar/SatisSayfasi.razor:102` | `if (!Dene(() => satis = S.Satis.SatisYap(urun.Id, _adet, ozelFiyat)))` | Web: "Satışı tamamla" |
| 2 | `Business/SatisServisi.cs:19` | `public Satis SatisYap(int urunId, int adet, decimal? ozelFiyat = null)` | **Satışı yapan servis metodu** |
| 3 | `Business/SatisServisi.cs:22` | `var urun = urunler.Bul(urunId) ?? throw new IsKuraliHatasi("Ürün bulunamadı (silinmiş olabilir).");` | Ürün veritabanından güncel haliyle okunur |
| 4 | `Business/SatisServisi.cs:23` | `oturum.KendiDukkani(urun.DukkanId);` | Başka dükkanın ürünü satılamaz |
| 5 | `Business/SatisServisi.cs:29` | `if (fiyat < urun.AlisFiyati && oturum.Rol != Rol.Yonetici)` | İndirim yetkisi: satıcı maliyetin altına inemez |
| 6 | `Business/SatisServisi.cs:32` | `urun.StokDusur(adet);` | Stok düşürülür |
| 7 | `Domain/Urunler.cs:89` | `if (adet > StokAdedi)` | Stok yetmezse hata; hiçbir şey değişmez |
| 8 | `Domain/Urunler.cs:91` | `StokAdedi -= adet;` | **Stok burada düşer** |
| 9 | `Business/SatisServisi.cs:34` | `var satis = new Satis` | Satış kaydı hazırlanır (fiyat, alış fiyatı, satıcı, tarih) |
| 10 | `Business/SatisServisi.cs:47` | `satislar.Ekle(satis);` | Satış kaydı ve yeni stok **tek `SaveChanges`** ile yazılır: ya ikisi birden ya hiçbiri |
| 11 | `Business/SatisServisi.cs:49` | `urunServisi.KritikStokDenetle(urun);` | Stok kritikse uyarı (bkz. 3.9) |

### 3.9 Kritik stok uyarısı `[KH-08]`

| # | Dosya:satır | Çalışan kod | Ne yapar |
| --- | --- | --- | --- |
| 1 | `Business/UrunServisi.cs:35` | `public event EventHandler<KritikStokEventArgs>? KritikStokOlustu;` | **Olay (event)** tanımı |
| 2 | `Desktop/AnaForm.cs:72` | `servisler.Urunler.KritikStokOlustu += KritikStokOlustu;` | Ana pencere olaya abone olur |
| 3 | `Business/UrunServisi.cs:228` | `if (urun.KritikMi)` | Ekleme, güncelleme, satış ve siparişten sonra denetlenir |
| 4 | `Domain/Urunler.cs:70` | `public bool KritikMi => StokAdedi <= KritikStok;` | Kritik = stok ≤ kritik seviye |
| 5 | `Business/UrunServisi.cs:229` | `KritikStokOlustu?.Invoke(this, new KritikStokEventArgs(urun));` | Olay tetiklenir: abone olan herkese haber gider |
| 6 | `Desktop/AnaForm.cs:83` | `BeginInvoke(() => MessageBox.Show(this, mesaj + "\n\nSipariş vermeyi unutmayın.", "Kritik stok", MessageBoxButtons.OK, MessageBoxIcon.Warning));` | Masaüstü: uyarı penceresi açılır |
| 7 | `Desktop/AnaForm.cs:73` | `Shown += (_, _) => AcilistaKritikStokUyarisi();` | Program açılınca da kritik ürünler listelenir |
| 8 | `Web/Sayfalar/SatisSayfasi.razor:110` | `if (guncel.KritikMi)` | Web: satıştan sonra uyarı kutusu; menüde kırmızı sayı rozeti |

> Servis, formu tanımaz; yalnızca "stok kritik" diye haber verir. Bu yapıya **gözlemci (observer) deseni** denir.

### 3.10 Raporlar `[KH-09]` (yalnızca yönetici)

| # | Dosya:satır | Çalışan kod | Ne yapar |
| --- | --- | --- | --- |
| 1a | `Desktop/RaporlarSekmesi.cs:101` | `var ozet = _rapor.Ozet(bas, bit);` | Masaüstü: tarih seçilip rapor istenir |
| 1b | `Web/Sayfalar/RaporlarSayfasi.razor:132` | `private void Hesapla() => Dene(() =>` | Web: "Göster" |
| 2 | `Business/RaporServisi.cs:24` | `oturum.YoneticiGerekli();` | Yalnızca yönetici |
| 3 | `Business/RaporServisi.cs:28` | `return satislar.Araliktakiler(UtcBaslangic(bas), UtcBaslangic(bit.AddDays(1)), oturum.CalisanDukkani());` | Seçilen günlerin satışları, yalnızca kendi dükkanı |
| 4 | `Data/Depolar.cs:85` | `public List<Satis> Araliktakiler(DateTime basUtc, DateTime bitUtc, int dukkanId) =>` | Veritabanı sorgusu |
| 5 | `Business/RaporServisi.cs:31` | `public RaporOzeti Ozet(DateOnly bas, DateOnly bit)` | Ciro, kâr, satış sayısı, stok değeri, kritik ürün sayısı (LINQ ile) |
| 6 | `Business/RaporServisi.cs:44` | `public List<SatisGrubu> EnCokSatanlar(DateOnly bas, DateOnly bit, int adet = 10) =>` | En çok satanlar; `KategoriBazli()` ve `Gunluk()` da aynı dosyada |
| 7 | `Domain/Varliklar.cs:57` | `public decimal Kar => (BirimFiyat - BirimAlisFiyati) * Adet;` | Bir satışın kârı |

### 3.11 Müşteri: üye olma `[KH-11b]`

| # | Dosya:satır | Çalışan kod | Ne yapar |
| --- | --- | --- | --- |
| 1 | `Web/Sayfalar/KayitSayfasi.razor:36` | `var tamam = Dene(() => S.KayitOl(_ad, _eposta, _parola, _tekrar));` | "Üye ol" butonu |
| 2 | `Business/Oturum.cs:131` | `public void KayitOl(string adSoyad, string eposta, string parola, string parolaTekrar, DateTime simdiUtc)` | Ad, e-posta, parola kuralları |
| 3 | `Business/Oturum.cs:140` | `if (parola is null \|\| parola.Length < 8 \|\| !parola.Any(char.IsLetter) \|\| !parola.Any(char.IsDigit))` | Parola en az 8 karakter, harf ve rakam |
| 4 | `Business/Oturum.cs:151` | `ParolaHash = ParolaHasleyici.Hashle(parola),` | Parola özetlenerek saklanır |
| 5 | `Business/Oturum.cs:152` | `Rol = Rol.Musteri,` | Kayıtla yalnızca müşteri hesabı açılır |
| 6 | `Business/Oturum.cs:155` | `oturum.Ac(yeni.Id, yeni.AdSoyad, yeni.Rol);` | Kayıttan sonra otomatik giriş |

### 3.12 Müşteri: sepete ekleme `[KH-11a]`

| # | Dosya:satır | Çalışan kod | Ne yapar |
| --- | --- | --- | --- |
| 1 | `Web/Sayfalar/MagazaSayfasi.razor:326` | `_urunler = S.Urunler.Katalog(new KatalogFiltresi(_arama, _kategori, _dukkanId, _markalar.ToList(),` | Vitrin yüklenir (giriş gerekmez, filtreler için bkz. 3.17) |
| 2 | `Business/UrunServisi.cs:69` | `public List<KatalogUrunu> Katalog(string? arama = null, string? kategori = null, int? dukkanId = null)` | Tüm dükkanların ürünleri; alış fiyatı dışarı verilmez |
| 3 | `Web/Bilesenler/UrunKarti.razor:72` | `Sepet.Ekle(Urun.Id, $"{Urun.Marka} {Urun.Ad}".Trim(), Urun.Fiyat, 1, Urun.Stok, Urun.DukkanAdi);` | "Sepete ekle" butonu (her ürün kartında, bkz. 3.18) |
| 4 | `Domain/Siparisler.cs:25` | `public void Ekle(int urunId, string urunAdi, decimal birimFiyat, int adet, int azamiAdet, string dukkanAdi = "")` | Sepet sınıfı |
| 5 | `Domain/Siparisler.cs:31` | `if (yeniAdet > azamiAdet)` | Sepetteki adet stoğu geçemez |

### 3.13 Müşteri: sipariş verme `[KH-11d]`

| # | Dosya:satır | Çalışan kod | Ne yapar |
| --- | --- | --- | --- |
| 1 | `Web/Sayfalar/SepetSayfasi.razor:108` | `private void OdemeyeGec()` | "Ödemeye geç": giriş yoksa giriş sayfasına yollar, sepet korunur |
| 2 | `Web/Sayfalar/OdemeSayfasi.razor:103` | `var tamam = Dene(() => olusan = S.Siparis.SiparisVer(Sepet,` | "Siparişi onayla" |
| 3 | `Business/SiparisServisi.cs:74` | `public List<Siparis> SiparisVer(Sepet sepet, TeslimatBilgisi teslimat, KartBilgisi kart)` | **Siparişi oluşturan servis metodu** |
| 4 | `Business/SiparisServisi.cs:76` | `oturum.MusteriGerekli();` | Yalnızca müşteri hesabı |
| 5 | `Business/SiparisServisi.cs:88` | `var odeme = DemoOdeme.Onayla(kart, simdi);` | Demo kart denetimi (Luhn, son kullanma, CVC). Para çekilmez |
| 6 | `Business/SiparisServisi.cs:99` | `urun.StokDusur(kalem.Adet);` | Her kalem için stok düşer |
| 7 | `Business/SiparisServisi.cs:102` | `if (!dukkanSiparisleri.TryGetValue(urun.DukkanId, out var grup))` | Kalemler dükkana göre gruplanır: her dükkana ayrı sipariş |
| 8 | `Business/SiparisServisi.cs:145` | `urunler.DegisiklikleriAt();` | Bir kalemde hata olursa önceki stok düşüşleri geri alınır |
| 9 | `Business/SiparisServisi.cs:149` | `siparisler.Ekle(dukkanSiparisleri.Values);` | Siparişler, kalemler, satış kayıtları ve stoklar |
| 10 | `Data/Depolar.cs:120` | `Kaydet();` | …tek `SaveChanges` ile yazılır |
| 11 | `Business/SiparisServisi.cs:150` | `sepet.Bosalt();` | Sepet boşaltılır |

### 3.14 Sipariş ilerletme ve iptal `[KH-11g]` `[KH-11h]`

| # | Dosya:satır | Çalışan kod | Ne yapar |
| --- | --- | --- | --- |
| 1a | `Desktop/SiparislerSekmesi.cs:31` | `_ilerlet.Click += (_, _) => Islem(id => _siparisler.Ilerlet(id), null);` | Masaüstü: "İlerlet" |
| 1b | `Web/Sayfalar/SiparislerSayfasi.razor:54` | `if (!Dene(() => S.Siparis.Ilerlet(id)))` | Web: "→ Hazırlanıyor" gibi buton |
| 2 | `Business/SiparisServisi.cs:171` | `oturum.KendiDukkani(siparis.DukkanId);` | Yalnızca siparişin dükkanı |
| 3 | `Domain/Siparisler.cs:115` | `Durum += 1;` | Alındı → Hazırlanıyor → Kargoda → Teslim edildi |
| 4a | `Web/Sayfalar/SiparislerimSayfasi.razor:41` | `private void IptalEt(int id)` | Müşteri iptali (dükkan iptali: `SiparislerSayfasi.razor:62`) |
| 4b | `Business/SiparisServisi.cs:184` | `if (siparis.MusteriId != oturum.KullaniciId)` | Müşteri yalnızca kendi siparişini iptal eder |
| 5 | `Domain/Siparisler.cs:122` | `Durum = SiparisDurumu.Iptal;` | Durum "İptal" olur (kargodaysa olmaz) |
| 6 | `Business/SiparisServisi.cs:193` | `urun.StokEkle(kalem.Adet);` | Ürünler stoğa geri eklenir |
| 7 | `Business/SiparisServisi.cs:195` | `satislar.Kaldir(satis);` | Siparişin satış kayıtları silinir (raporlardan düşer) |

### 3.15 Dükkan ayrımı (pazaryeri) `[KH-12]`

Telefoncu Merkez ve Deniz GSM aynı veritabanını kullanır, ama birbirinin verisini göremez:

| # | Dosya:satır | Çalışan kod | Ne yapar |
| --- | --- | --- | --- |
| 1 | `Business/Oturum.cs:125` | `oturum.Ac(kullanici.Id, kullanici.AdSoyad, kullanici.Rol, kullanici.DukkanId, dukkan?.Ad ?? "");` | Girişte çalışanın dükkanı oturuma yazılır |
| 2 | `Business/Oturum.cs:38` | `public int CalisanDukkani()` | Listeler, raporlar, satışlar bu dükkanla süzülür |
| 3 | `Business/Oturum.cs:47` | `if (kayitDukkanId != CalisanDukkani())` | Başka dükkanın kaydına dokunulursa… |
| 4 | `Business/Oturum.cs:48` | `throw new YetkisizErisimHatasi("Bu kayıt sizin dükkanınıza ait değil.");` | …işlem reddedilir |

### 3.16 Çalışan: ürün filtreleme, kâr yüzdesi ve en çok satanlar `[KH-14]`

Yönetici ve satıcı giriş yaptıktan sonra Ürünler sayfasında görür. Her ürünün geliş (alış) fiyatı, birim kârı, kâr yüzdesi ve son 30 günde kaç adet sattığı listelenir.

| # | Dosya:satır | Çalışan kod | Ne yapar |
| --- | --- | --- | --- |
| 1a | `Web/Sayfalar/UrunlerSayfasi.razor:42` | `<select @bind="_siralama" @bind:after="Listele">` | Web: filtre ya da sıralama değişince liste yenilenir (arama, kategori, marka, stok durumu, fiyat aralığı) |
| 1b | `Desktop/UrunlerSekmesi.cs:56` | `_stok.SelectedIndexChanged += (_, _) => Yenile();` | Masaüstü: stok durumu ve sıralama kutuları |
| 2a | `Web/Sayfalar/UrunlerSayfasi.razor:242` | `_liste = S.Rapor.UrunPerformanslari(new UrunFiltresi(` | Web: seçilen filtreler `UrunFiltresi` nesnesine konup servise gönderilir |
| 2b | `Desktop/UrunlerSekmesi.cs:107` | `var liste = _s.Rapor.UrunPerformanslari(filtre);` | Masaüstü: aynı servis |
| 3 | `Business/RaporServisi.cs:75` | `public List<UrunPerformansi> UrunPerformanslari(UrunFiltresi filtre, int gun = 30)` | **Kâr ve satış performansını hesaplayan metot** |
| 4 | `Business/RaporServisi.cs:77` | `oturum.PersonelGerekli();` | Yalnızca dükkan çalışanı (müşteri göremez) |
| 5 | `Business/RaporServisi.cs:85` | `.GroupBy(s => s.UrunId!.Value)` | Son 30 günün satışları ürüne göre gruplanır: adet, ciro, kâr |
| 6 | `Business/RaporServisi.cs:88` | `var liste = urunServisi.Listele(filtre).Select(u => satisToplamlari.TryGetValue(u.Id, out var t)` | Filtreye uyan ürünler satış toplamlarıyla birleştirilir |
| 7 | `Business/UrunServisi.cs:44` | `public List<Urun> Listele(UrunFiltresi filtre)` | **Filtreleri uygulayan metot**: kendi dükkanı, arama, kategori, marka… |
| 8 | `Business/UrunServisi.cs:52` | `StokDurumu.Kritik => u.KritikMi,` | …stok durumu (stokta / kritik / tükenen)… |
| 9 | `Business/UrunServisi.cs:152` | `private static bool FiyatAraliginda(decimal fiyat, decimal? enAz, decimal? enCok) =>` | …ve fiyat aralığı |
| 10 | `Domain/Urunler.cs:76` | `public decimal KarYuzdesi => SatisFiyati == 0 ? 0 : Math.Round(BirimKar / SatisFiyati * 100, 1);` | **Kâr yüzdesi**: satış fiyatının yüzde kaçı kâr olarak kalır (alış 80, satış 100 → %20) |
| 11 | `Business/RaporServisi.cs:94` | `UrunSiralama.EnCokSatan => liste.OrderByDescending(p => p.SatilanAdet).ThenByDescending(p => p.Ciro),` | Sıralama: en çok satan, kâr %, fiyat, stok |
| 12 | `Desktop/UrunlerSekmesi.cs:114` | `Arayuz.Para(u.SatisFiyati), Arayuz.Para(u.BirimKar), Arayuz.Oran(u.KarYuzdesi),` | Tabloya geliş fiyatı, birim kâr ve kâr % yazılır (web'de renkli kâr çubuğu) |

Web sayfasının üstündeki özet kartları (ortalama kâr, 30 günde satılan, kâr, stok değeri) ve "En çok satanlar" ile "En yüksek kâr yüzdesi" listeleri aynı `_liste` üzerinden hesaplanır (`UrunlerSayfasi.razor`, `[KH-14d]`).

### 3.17 Müşteri: vitrin filtreleri `[KH-15]`

| # | Dosya:satır | Çalışan kod | Ne yapar |
| --- | --- | --- | --- |
| 1 | `Web/Sayfalar/MagazaSayfasi.razor:122` | `<aside class="filtre-paneli @(_filtrelerAcik ? "acik" : null)">` | Sol panel: dükkan, kategori, marka, fiyat aralığı, yalnızca stokta olanlar |
| 2 | `Web/Sayfalar/MagazaSayfasi.razor:190` | `<select @bind="_siralama" @bind:after="FiltreDegisti">` | Sıralama: önerilen, fiyat (artan / azalan), ada göre |
| 3 | `Web/Sayfalar/MagazaSayfasi.razor:326` | `_urunler = S.Urunler.Katalog(new KatalogFiltresi(_arama, _kategori, _dukkanId, _markalar.ToList(),` | Seçimler `KatalogFiltresi` nesnesiyle servise gider |
| 4 | `Business/UrunServisi.cs:130` | `public List<KatalogUrunu> Katalog(KatalogFiltresi filtre)` | **Vitrin filtresini uygulayan metot** |
| 5 | `Business/UrunServisi.cs:135` | `.Where(u => !filtre.YalnizStokta \|\| u.StoktaVar);` | Tükenenleri gizleme |
| 6 | `Business/UrunServisi.cs:142` | `_ => liste.OrderBy(u => u.StoktaVar ? 0 : 1),` | Önerilen sıralama: stokta olanlar önce |
| 7 | `Web/Bilesenler/UrunKarti.razor:72` | `Sepet.Ekle(Urun.Id, $"{Urun.Marka} {Urun.Ad}".Trim(), Urun.Fiyat, 1, Urun.Stok, Urun.DukkanAdi);` | "Sepete ekle" → sağ altta bildirim; kartta "✓ Sepette (n)" görünür |

> Vitrinde alış fiyatı, kâr ve satış adedi **gösterilmez**; bunlar yalnızca giriş yapan dükkan çalışanına açıktır (`KatalogUrunu` kaydında alış fiyatı alanı yoktur).

### 3.18 Mağaza arayüzü: vitrin, ürün detayı, favoriler, sepet `[KH-16]`

Müşteri tarafı büyük pazaryeri sitelerinin düzenini izler: üstte arama ve kategori menüsü, ana sayfada kampanya bandı ve ürün şeritleri, her ürünün detay sayfası, favoriler ve dükkana göre gruplanmış sepet. Stiller `wwwroot/css/magaza.css` dosyasında; renk, boşluk ve köşe ölçüleri dosyanın başındaki **tasarım belirteçlerinden** (`--m-ana`, `--m-4`…) gelir.

**Üst menü ve arama**

| # | Dosya:satır | Çalışan kod | Ne yapar |
| --- | --- | --- | --- |
| 1 | `Web/App.razor:64` | `<form class="ust-arama" @onsubmit="UstAramaYap" @onsubmit:preventDefault>` | Üstteki arama kutusu (Enter ya da 🔍) |
| 2 | `Web/App.razor:221` | `private void UstAramaYap() => MagazayaGit(arama: _ustArama.Trim(), liste: true);` | Aramayla ürün listesine gider |
| 3 | `Web/App.razor:95` | `<nav class="kategori-menusu">` | Kategori, marka ve dükkan menüsü |
| 4 | `Web/App.razor:205` | `public void MagazayaGit(string? arama = null, string? kategori = null, string? marka = null, int? dukkanId = null, bool liste = false)` | **Mağazada gezinmeyi yöneten metot**: isteği `MagazaIstegi` kaydına koyar |
| 5 | `Web/App.razor:130` | `default: <MagazaSayfasi @key="_magazaAnahtari" Istek="MagazaIstegi" />; break;` | Anahtar değişince mağaza sayfası yeni istekle baştan kurulur |

**Ana sayfa (vitrin)**

| # | Dosya:satır | Çalışan kod | Ne yapar |
| --- | --- | --- | --- |
| 1 | `Web/Sayfalar/MagazaSayfasi.razor:268` | `_listeModu = Istek.Liste;` | Filtre yoksa vitrin, varsa ürün listesi gösterilir |
| 2 | `Web/Sayfalar/MagazaSayfasi.razor:11` | `<section class="kampanya" aria-roledescription="carousel">` | Kampanya bandı: 3 slayt, oklar ve noktalar |
| 3 | `Web/Sayfalar/MagazaSayfasi.razor:291` | `_zamanlayici = new Timer(_ => InvokeAsync(() => { SlaytaGit(_slayt + 1); StateHasChanged(); }),` | Slaytlar 6 saniyede bir kendiliğinden değişir |
| 4 | `Web/Sayfalar/MagazaSayfasi.razor:264` | `_cokSatanlar = S.Rapor.VitrinCokSatanlar(12);` | "Çok satanlar" şeridi |
| 5 | `Business/RaporServisi.cs:62` | `public List<KatalogUrunu> VitrinCokSatanlar(int adet = 12, int gun = 30)` | Son 30 günde en çok satılanlar; **giriş gerekmez, satış adedi dışarı verilmez** |
| 6 | `Data/Depolar.cs:77` | `public Dictionary<int, int> UrunAdetleri(DateTime basUtc, DateTime bitUtc) =>` | Tüm dükkanlarda ürün başına satılan adet |
| 7 | `Web/Sayfalar/MagazaSayfasi.razor:282` | `private void VitriniHazirla()` | Diğer şeritler: en yeni iPhone'lar, 8 kılıf çeşidi, şarj ve ses |

**Ürün kartı (her sayfada aynı bileşen)**

| # | Dosya:satır | Çalışan kod | Ne yapar |
| --- | --- | --- | --- |
| 1 | `Web/Bilesenler/UrunKarti.razor:5` | `<article class="urun-kart @(Urun.StoktaVar ? null : "tukendi")" @onclick="Ac">` | Karta tıklanınca ürün detayı açılır |
| 2 | `Web/App.razor:214` | `public void UrunuAc(int urunId)` | Detay sayfasına geçiş |
| 3 | `Web/Bilesenler/UrunKarti.razor:72` | `Sepet.Ekle(Urun.Id, $"{Urun.Marka} {Urun.Ad}".Trim(), Urun.Fiyat, 1, Urun.Stok, Urun.DukkanAdi);` | **"Sepete ekle" düğmesi** (kural `Sepet` sınıfında: stoktan fazla eklenemez) |
| 4 | `Web/App.razor:232` | `public async void Bildir(string mesaj, bool hata = false)` | Sağ altta 3 saniyelik bildirim |
| 5 | `Web/Bilesenler/UrunKarti.razor:83` | `var eklendi = Favoriler.Degistir(Urun.Id);` | ♡ düğmesi: favorilere ekler ya da çıkarır |

**Ürün detayı**

| # | Dosya:satır | Çalışan kod | Ne yapar |
| --- | --- | --- | --- |
| 1 | `Web/Sayfalar/UrunDetaySayfasi.razor:104` | `protected override void Yukle() => Dene(() => _detay = S.Urunler.Detay(UrunId));` | Sayfa açılınca detay istenir |
| 2 | `Business/UrunServisi.cs:79` | `public UrunDetayi Detay(int urunId)` | **Ürün detayını hazırlayan metot** |
| 3 | `Business/UrunServisi.cs:91` | `.Where(x => AyniModel(x.UyumluModel, telefon.Ad))` | Telefonsa: o modele uyumlu aksesuarlar, kılıflar önce |
| 4 | `Business/UrunServisi.cs:95` | `else if (urun is Aksesuar aksesuar && aksesuar.UyumluModel.Length > 0)` | Aksesuarsa: uyumlu olduğu telefon ve aynı modelin diğer aksesuarları |
| 5 | `Business/UrunServisi.cs:116` | `return new UrunDetayi(VitrinKaydi(urun, adlar), urun.Ozellikler(), baslik,` | Özellik tablosu `Ozellikler()` ile alınır |
| 6 | `Domain/Urunler.cs:103` | `public virtual IReadOnlyList<UrunOzelligi> Ozellikler() =>` | **Çok biçimlilik**: temel sınıf Kategori, Marka, Model satırlarını verir… |
| 7 | `Domain/Urunler.cs:124` | `new("Dahili hafıza", $"{DepolamaGb} GB"),` | …Telefon hafıza, RAM ve renk ekler; Kılıf malzeme, Şarj aleti güç, Kulaklık bağlantı ekler |
| 8 | `Web/Sayfalar/UrunDetaySayfasi.razor:110` | `if (Dene(() => Sepet.Ekle(u.Id, $"{u.Marka} {u.Ad}".Trim(), u.Fiyat, _adet, u.Stok, u.DukkanAdi)))` | Seçilen adetle sepete ekleme |

**Favoriler ve sepet**

| # | Dosya:satır | Çalışan kod | Ne yapar |
| --- | --- | --- | --- |
| 1 | `Domain/Siparisler.cs:56` | `public sealed class Favoriler` | Favori listesi sınıfı (bellekte, `Sepet` gibi) |
| 2 | `Domain/Siparisler.cs:66` | `public bool Degistir(int urunId)` | Varsa çıkarır, yoksa en üste ekler |
| 3 | `Web/Program.cs:23` | `builder.Services.AddSingleton(new Favoriler()); // [KH-16c] begenilen urunler (bu sekmede)` | Uygulama boyunca tek favori listesi |
| 4 | `Web/Sayfalar/FavorilerSayfasi.razor:35` | `_urunler = Favoriler.Urunler.Where(katalog.ContainsKey).Select(id => katalog[id]).ToList();` | Favorilerim sayfası |
| 5 | `Web/Sayfalar/SepetSayfasi.razor:84` | `private IEnumerable<IGrouping<string, SepetKalemi>> Gruplar => Sepet.Kalemler.ToList().GroupBy(k => k.DukkanAdi);` | Sepet dükkana göre gruplanır ("Satıcı: Deniz GSM") |
| 6 | `Web/Sayfalar/SepetSayfasi.razor:4` | `<AlisverisAdimlari Adim="1" />` | Üstte adım çubuğu: Sepet → Teslimat ve ödeme → Sipariş onayı |
| 7 | `Web/Sayfalar/SepetSayfasi.razor:108` | `private void OdemeyeGec()` | "Sepeti onayla" (giriş yoksa önce giriş, bkz. 3.13) |

---

## 4. Hata mesajı ekrana nasıl gelir?

Kurallar servislerde ve nesnelerde `throw` ile hata fırlatır. Ekran bu hatayı `Dene()` ile yakalar:

| Dosya:satır | Çalışan kod | Ne yapar |
| --- | --- | --- |
| `Domain/Urunler.cs:90` | `throw new IsKuraliHatasi($"Yetersiz stok: '{Ad}' için stokta {StokAdedi} adet var, {adet} adet istendi.");` | Örnek: kural ihlali |
| `Desktop/Arayuz.cs:18` | `catch (IsKuraliHatasi hata)` | Masaüstü yakalar… |
| `Desktop/Arayuz.cs:20` | `MessageBox.Show(hata.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);` | …mesaj kutusunda gösterir |
| `Web/Arayuz.cs:154` | `catch (IsKuraliHatasi h)` | Web yakalar… |
| `Web/Arayuz.cs:156` | `Hata = h.Message;` | …sayfadaki kırmızı kutuda gösterir |

---

## 5. Nesne tabanlı programlama kavramları nerede?

| Kavram | Nerede | Dosya:satır |
| --- | --- | --- |
| **Soyut sınıf (abstraction)** | `Urun` doğrudan `new` ile oluşturulamaz | `Domain/Urunler.cs:9` |
| **Kalıtım (inheritance)** | `Telefon : Urun`, `Aksesuar : Urun`, `Kilif : Aksesuar` (çok seviyeli) | `Domain/Urunler.cs:110`, `:119`, `:127` |
| **Kapsülleme (encapsulation)** | Alanlar `private`; hatalı değer `set` bloğunda engellenir | `Domain/Urunler.cs:11` |
| **Soyut üye** | Her alt sınıf `Kategori`'yi yazmak zorunda | `Domain/Urunler.cs:79` |
| **Çok biçimlilik (polymorphism)** | `DetayBilgisi()` ve `Ozellikler()` her sınıfta farklı çalışır (`virtual` / `override`) | `Domain/Urunler.cs:82`, `:114` |
| **Fabrika deseni** | Kategori adından doğru nesne | `Domain/Urunler.cs:195` |
| **Olay (event) / gözlemci** | Kritik stok uyarısı | `Business/UrunServisi.cs:35` |
| **Generic sınıf** | Ortak depo `Depo<T>` | `Data/Depolar.cs:8` |
| **Durum makinesi** | Sipariş durumları | `Domain/Siparisler.cs:111` |
| **Katmanlı mimari** | Ekran → Servis → Domain → Depo | Bölüm 1 |

---

## 6. Etiket listesi (KH numaraları)

| Etiket | Konu | Bölüm |
| --- | --- | --- |
| KH-00 | Ürün sınıfları | 5 |
| KH-01 | Açılış ve giriş | 3.1, 3.2 |
| KH-02, KH-03 | Ürün listesi, arama | 3.3 |
| KH-04 | Yeni ürün | 3.4 |
| KH-05 | Ürün düzenleme | 3.5 |
| KH-06 | Ürün silme | 3.6 |
| KH-07 | Satış | 3.8 |
| KH-08 | Kritik stok uyarısı | 3.9 |
| KH-09 | Raporlar | 3.10 |
| KH-10 | Stok girişi | 3.7 |
| KH-11 | Mağaza, sepet, sipariş | 3.11 – 3.14 |
| KH-12 | Dükkanlar (pazaryeri) | 3.15 |
| KH-13 | Ürün görselleri, Deniz GSM iPhone kataloğu | 2 (görsel satırı) |
| KH-14 | Çalışan filtreleri, kâr yüzdesi, en çok satanlar | 3.16 |
| KH-15 | Müşteri vitrini ve filtreleri | 3.17 |
| KH-16 | Mağaza arayüzü: vitrin, ürün kartı, detay, favoriler, sepet, tasarım sistemi | 3.18 |

---

## 7. Testler hangi kuralı sınıyor?

| Test dosyası | Sınadığı |
| --- | --- |
| `UrunModelTestleri.cs` | Kapsülleme kuralları, `StokDusur`, çok biçimli `DetayBilgisi`, fabrika |
| `UrunServisiTestleri.cs` | Rol yetkileri, zararına fiyat, kategori değiştirilemez, Türkçe arama, kritik stok olayı |
| `SatisTestleri.cs` | Stok düşümü, yetersiz stok, indirim yetkisi, satışın tek işlemde yazılması |
| `RaporVeKimlikTestleri.cs` | Rapor hesapları, giriş, parola özeti |
| `SiparisTestleri.cs` | Sepet, demo ödeme, kayıt, sipariş, iptal, yetki |
| `DukkanTestleri.cs` | Dükkanların birbirinin verisini görememesi, siparişin dükkanlara bölünmesi |
| `FiltreVeKarlilikTestleri.cs` | Kâr yüzdesi hesabı, filtreler, en çok satanlar, müşterinin kâr bilgisini görememesi, vitrin filtreleri |
| `MagazaTestleri.cs` | Çok biçimli özellik tablosu, telefon ↔ kılıf uyumu, favoriler, vitrindeki çok satanlar |
| `GorselTestleri.cs` | iPhone kataloğu, görsel dosyaları ve kaynakları |
| `UctanUcaTestleri.cs` | Bütün akış hem SQLite hem bellek içi veritabanında |

> Satır numaraları v0.5.0 koduna göredir. Kod değişirse numaralar kayabilir; o zaman `KH` etiketini ya da metot adını Ctrl+Shift+F ile aratın.

---

## 8. Dosya rehberi: hangi dosyada hangi metot var?

Her dosyanın ne işe yaradığı ve içindeki sınıf ile metotların başladığı satır. Bir metodun ne yaptığını görmek için satırına git; o metot bir akışta geçiyorsa bölüm 3'te adım adım anlatılıyor.

### 8.1 Domain: sınıflar ve nesnenin kendi kuralları

- **`Domain/Hatalar.cs`** — Kural ihlali (`IsKuraliHatasi`) ve yetki (`YetkisizErisimHatasi`) hataları.
  **IsKuraliHatasi** `:5` · **YetkisizErisimHatasi** `:7`
- **`Domain/Siparisler.cs`** — Sipariş, sipariş kalemi, sipariş durumları; müşterinin `Sepet`i ve `Favoriler`i.
  **SiparisDurumu** `:3` · **Sepet** `:15` · Ekle() `:25` · AdetDegistir() `:39` · Cikar() `:49` · Bosalt() `:51` · **Favoriler** `:56` · Iceriyor() `:63` · Degistir() `:66` · Cikar() `:74` · **SepetKalemi** `:77` · **Siparis** `:89` · Ilerlet() `:111` · IptalEt() `:118` · DurumAdi() `:125` · **SiparisKalemi** `:135`
- **`Domain/Urunler.cs`** — Ürün sınıfları: soyut `Urun`, `Telefon`, `Aksesuar`, `Kilif`, `SarjAleti`, `Kulaklik`; kategori sabitleri ve `UrunFabrikasi`.
  **Urun** `:9` · DetayBilgisi() `:82` · StokDusur() `:85` · StokEkle() `:95` · Ozellikler() `:103` · ToString() `:106` · **Telefon** `:110` · DetayBilgisi() `:118` · Ozellikler() `:121` · **Aksesuar** `:131` · DetayBilgisi() `:135` · Ozellikler() `:138` · **Kilif** `:142` · DetayBilgisi() `:148` · Ozellikler() `:151` · **SarjAleti** `:155` · DetayBilgisi() `:161` · Ozellikler() `:163` · **Kulaklik** `:167` · DetayBilgisi() `:173` · Ozellikler() `:175` · **UrunOzelligi** `:180` · **Kategoriler** `:182` · **UrunFabrikasi** `:193` · Olustur() `:195`
- **`Domain/Varliklar.cs`** — Roller, `Dukkan`, `Kullanici`, `Satis` (satış kaydı ve kârı).
  **Rol** `:3` · **Dukkan** `:11` · **Kullanici** `:22` · **Satis** `:40`

### 8.2 Data: veritabanı ve depolar

- **`Data/Depolar.cs`** — Depolar (veri erişimi): ortak `Depo<T>` ve ürün, satış, kullanıcı, sipariş, dükkan depoları.
  **Depo** `:8` · Listele() `:12` · Bul() `:15` · Ekle() `:17` · Kaldir() `:25` · Sil() `:28` · DegisiklikleriAt() `:35` · Kaydet() `:39` · **UrunDeposu** `:53` · Dukkanin() `:56` · Getir() `:59` · Guncelle() `:62` · **SatisDeposu** `:74` · UrunAdetleri() `:77` · Araliktakiler() `:85` · SipariseAitler() `:92` · Sonlar() `:95` · **KullaniciDeposu** `:99` · EpostaIleBul() `:101` · EpostaVarMi() `:104` · **SiparisDeposu** `:107` · Ekle() `:111` · KalemleriyleBul() `:124` · Musterinin() `:127` · Dukkanin() `:133` · **DukkanDeposu** `:140` · Getir() `:142`
- **`Data/GorselKaynaklari.cs`** — Commons fotoğraflarının yazar, lisans ve kaynak listesi.
  **GorselKaynagi** `:8` · **GorselKaynaklari** `:10`
- **`Data/StokDbContext.cs`** — EF Core veritabanı modeli: tablolar, kalıtım (TPH), ilişkiler ve indeksler.
  **StokDbContext** `:8` · OnModelCreating() `:16`
- **`Data/TasarimZamaniDbContextFabrikasi.cs`** — `dotnet ef` komutlarının (migration) veritabanına ulaşması için.
  **TasarimZamaniDbContextFabrikasi** `:7` · CreateDbContext() `:9`
- **`Data/VeriTohumlayici.cs`** — Demo verileri: dükkanlar, hesaplar, Telefoncu Merkez ve Deniz GSM ürünleri, geçmiş satışlar.
  **VeriTohumlayici** `:9` · Tohumla() `:17` · DukkanlariEkle() `:36` · HesaplariEkle() `:49` · UrunleriVeSatislariEkle() `:69` · MerkezUrunleri() `:99` · DenizGsmUrunleri() `:115` · ModelinKilifStilleri() `:160`

### 8.3 Business: servisler (iş kuralları, yetki)

- **`Business/Filtreler.cs`** — Filtre ve sonuç kayıtları: `UrunFiltresi`, `UrunPerformansi`, `KatalogFiltresi`.
  **StokDurumu** `:6` · **UrunSiralama** `:8` · **UrunFiltresi** `:10` · **UrunPerformansi** `:20` · **KatalogSiralama** `:26` · **KatalogFiltresi** `:28`
- **`Business/Oturum.cs`** — Oturum ve yetki (`OturumYoneticisi`), parola özeti (`ParolaHasleyici`), giriş ve kayıt (`KimlikServisi`).
  **OturumYoneticisi** `:9` · Ac() `:19` · Kapat() `:28` · CalisanDukkani() `:38` · KendiDukkani() `:45` · GirisGerekli() `:51` · PersonelGerekli() `:58` · MusteriGerekli() `:65` · YoneticiGerekli() `:72` · **ParolaHasleyici** `:81` · Hashle() `:86` · Dogrula() `:93` · **KimlikServisi** `:106` · GirisYap() `:114` · CikisYap() `:128` · KayitOl() `:131` · EpostaGecerliMi() `:158`
- **`Business/RaporServisi.cs`** — Raporlar, ürün kârlılığı ve son 30 günün satışları, vitrindeki çok satanlar.
  **RaporOzeti** `:6` · **SatisGrubu** `:14` · **GunlukCiro** `:16` · **RaporServisi** `:20` · Satislar() `:22` · Ozet() `:31` · EnCokSatanlar() `:44` · KategoriBazli() `:47` · Gunluk() `:51` · VitrinCokSatanlar() `:62` · UrunPerformanslari() `:75` · Bugun() `:104` · YerelGun() `:106` · UtcBaslangic() `:109` · Grupla() `:112`
- **`Business/SatisServisi.cs`** — Dükkanda satış: stok düşümü, indirim yetkisi, satış kaydı.
  **SatisServisi** `:7` · SatisYap() `:19` · SonSatislar() `:53`
- **`Business/Servisler.cs`** — Bütün servisleri kuran sınıf, demo hesaplar, masaüstü başlatıcı, sürüm bilgisi.
  **Servisler** `:9` · KayitOl() `:35` · **Demo** `:39` · Tohumla() `:49` · **UygulamaBaslatici** `:54` · VeritabaniYolu() `:56` · ContextOlustur() `:63` · Baslat() `:66` · **UygulamaSurumu** `:75`
- **`Business/SiparisServisi.cs`** — Demo ödeme ve müşteri siparişleri: sipariş verme, dükkanlara bölme, ilerletme, iptal.
  **TeslimatBilgisi** `:6` · **KartBilgisi** `:8` · **DemoOdeme** `:13` · Onayla() `:19` · LuhnGecerliMi() `:37` · **SiparisServisi** `:57` · SiparisVer() `:74` · Siparislerim() `:157` · TumSiparisler() `:164` · Ilerlet() `:167` · IptalEt() `:178`
- **`Business/UrunServisi.cs`** — Ürün ekleme, güncelleme, silme, stok girişi, listeleme ve filtreler, vitrin kataloğu, ürün detayı, kritik stok olayı.
  **UrunDetayi** `:9` · **KatalogUrunu** `:16` · **KritikStokEventArgs** `:21` · **UrunServisi** `:29` · Listele() `:40` · Listele() `:44` · Markalar() `:61` · Dukkanlar() `:64` · Katalog() `:69` · Detay() `:79` · AyniModel() `:121` · VitrinKaydi() `:125` · Katalog() `:130` · KatalogMarkalari() `:147` · MarkaListesi() `:149` · FiyatAraliginda() `:152` · Filtrele() `:155` · Getir() `:169` · Ekle() `:178` · Guncelle() `:189` · Sil() `:201` · StokGirisi() `:210` · KritikStoktakiler() `:220` · KritikStokDenetle() `:226` · KurallariDenetle() `:232` · Icerir() `:240`

### 8.4 Desktop: Windows Forms ekranları

- **`Desktop/AnaForm.cs`** — Masaüstü ana pencere: sekmeler, kritik stok uyarısı.
  **AnaForm** `:7` · KritikStokOlustu() `:77` · AcilistaKritikStokUyarisi() `:87` · KullaniciAlani() `:96` · SayfaEkle() `:108` · Dispose() `:144`
- **`Desktop/Arayuz.cs`** — Masaüstü yardımcıları: `Dene` (hata mesajı), para ve yüzde biçimi.
  **Arayuz** `:6` · Dene() `:11` · RolAdi() `:29` · Oran() `:37` · Para() `:39` · Tarih() `:42` · ParaKutusu() `:45` · SayiKutusu() `:53` · Sinirla() `:59` · SayiSor() `:62` · OzetKarti() `:94`
- **`Desktop/GirisForm.cs`** — Masaüstü giriş ekranı.
  **GirisForm** `:6` · TanitimPaneli() `:84`
- **`Desktop/Program.cs`** — Masaüstü uygulamasının başlangıç noktası (`Main`).
  **Program** `:6` · Main() `:9`
- **`Desktop/RaporlarSekmesi.cs`** — Masaüstü raporlar.
  **RaporlarSekmesi** `:6` · Yenile() `:95`
- **`Desktop/SatisSekmesi.cs`** — Masaüstü satış ekranı.
  **SatisSekmesi** `:7` · Yenile() `:64` · UrunSecildi() `:85` · ToplamiYaz() `:97` · SatisYap() `:100`
- **`Desktop/SiparislerSekmesi.cs`** — Masaüstü sipariş yönetimi (ilerlet, iptal).
  **SiparislerSekmesi** `:7` · Yenile() `:48` · DugmeleriAyarla() `:71` · Islem() `:79`
- **`Desktop/Tema.cs`** — Masaüstü renkleri ve tablo / düğme görünümü.
  **Tema** `:4` · BirincilDugme() `:24` · IkincilDugme() `:34` · TemelDugme() `:44` · Etiket() `:55` · Yigin() `:66` · Tablo() `:96` · Sutun() `:131` · SayfaBasligi() `:142` · **KartPanel** `:152` · OnPaint() `:162` · **Cubuk** `:170` · OnPaint() `:182`
- **`Desktop/UrunForm.cs`** — Masaüstü ürün ekleme ve düzenleme formu.
  **UrunForm** `:8` · Satir() `:88` · Goster() `:99` · AlanlariGoster() `:105` · NesnedenForma() `:118` · FormdanNesneye() `:146` · Kaydet() `:174`
- **`Desktop/UrunlerSekmesi.cs`** — Masaüstü ürün listesi: filtreler, kâr sütunları, yeni / düzenle / sil / stok girişi.
  **UrunlerSekmesi** `:7` · Yenile() `:99` · Secili() `:138` · YeniUrun() `:147` · Duzenle() `:155` · StokGirisi() `:165` · Sil() `:177`

### 8.5 Web: Blazor ekranları (canlı site)

- **`Web/App.razor`** — Web kabuğu: yönetim paneli menüsü ve mağaza kabuğu (arama, kategori menüsü, alt bilgi, bildirim), sayfa geçişleri.
  **Sayfa** `:179` · OnInitialized() `:203` · MagazayaGit() `:205` · UrunuAc() `:214` · UstAramaYap() `:221` · MenuSecili() `:223` · Bildir() `:232` · Dispose() `:245` · Secili() `:251` · PersonelMenusu() `:254` · Git() `:263` · Yenile() `:272` · GirisYapildi() `:274` · CikisYap() `:283`
- **`Web/Arayuz.cs`** — Web yardımcıları: para / yüzde biçimi, kategori simgesi, `SayfaTabani` (`Dene`), ürün formu taslağı, `MagazaIstegi`.
  **Arayuz** `:8` · RolAdi() `:12` · DurumSinifi() `:20` · Para() `:29` · Tarih() `:31` · Oran() `:35` · Gun() `:37` · BasHarfler() `:40` · Simge() `:52` · Yuzde() `:62` · **UrunTaslagi** `:68` · Olustur() `:86` · Urune() `:108` · **SayfaTabani** `:135` · Dene() `:145` · OnInitialized() `:166` · Yukle() `:177` · **MagazaIstegi** `:182`
- **`Web/Bilesenler/AlisverisAdimlari.razor`** — Sepet → Teslimat ve ödeme → Sipariş onayı adım çubuğu.
- **`Web/Bilesenler/SayfaBasligi.razor`** — Sayfa başlığı ve açıklaması.
- **`Web/Bilesenler/SiparisKarti.razor`** — Sipariş kartı (Siparişlerim ve yönetim sayfasında).
- **`Web/Bilesenler/UrunKarti.razor`** — Ürün kartı (her sayfada aynı): görsel, rozetler, favori, sepete ekle.
  Ac() `:65` · SepeteEkle() `:68` · FavoriDegistir() `:81`
- **`Web/Bilesenler/UrunSeridi.razor`** — Yatay kaydırılan ürün şeridi.
- **`Web/Bilesenler/Uyari.razor`** — Kırmızı hata ve yeşil bilgi kutusu.
- **`Web/Program.cs`** — Web uygulamasının başlangıcı: bellek içi veritabanı, servisler, sepet ve favoriler.
- **`Web/Sayfalar/FavorilerSayfasi.razor`** — Favorilerim.
  Yukle() `:32`
- **`Web/Sayfalar/GirisSayfasi.razor`** — Giriş ve demo hesap düğmeleri.
  Doldur() `:53` · Gir() `:60`
- **`Web/Sayfalar/KayitSayfasi.razor`** — Müşteri üye olma.
  KayitOl() `:30`
- **`Web/Sayfalar/KaynaklarSayfasi.razor`** — Görsel kaynakları (lisanslar).
- **`Web/Sayfalar/MagazaSayfasi.razor`** — Mağaza: vitrin (kampanya bandı, şeritler, dükkanlar) ve filtreli ürün listesi.
  Yukle() `:260` · VitriniHazirla() `:282` · **Kampanya** `:295` · SlaytaGit() `:312` · KategoriGorseli() `:314` · Dispose() `:321` · Listele() `:325` · FiltreDegisti() `:329` · DukkanSec() `:360` · KategoriSec() `:367` · MarkaDegistir() `:373` · FiyatSec() `:380` · StoktaKaldir() `:386` · AramayiTemizle() `:392` · Temizle() `:398`
- **`Web/Sayfalar/OdemeSayfasi.razor`** — Teslimat ve demo kart ödemesi, siparişi onaylama.
  Yukle() `:80` · TestKartiDoldur() `:89` · SiparisVer() `:96`
- **`Web/Sayfalar/RaporlarSayfasi.razor`** — Yönetim: raporlar (yalnızca yönetici).
  Yukle() `:122` · Aralik() `:124` · Hesapla() `:132`
- **`Web/Sayfalar/SatisSayfasi.razor`** — Yönetim: dükkanda satış.
  Yukle() `:74` · Yenile() `:76` · UrunSecildi() `:88` · SatisYap() `:95`
- **`Web/Sayfalar/SepetSayfasi.razor`** — Sepet: dükkana göre gruplu, adet değiştirme, sipariş özeti.
  Yukle() `:87` · AdetDegistir() `:90` · Cikar() `:102` · OdemeyeGec() `:108`
- **`Web/Sayfalar/SiparislerSayfasi.razor`** — Yönetim: dükkanın siparişleri (ilerlet, iptal).
  Yukle() `:50` · Ilerlet() `:52` · IptalEt() `:62`
- **`Web/Sayfalar/SiparislerimSayfasi.razor`** — Müşterinin siparişleri ve iptal.
  Yukle() `:38` · IptalEt() `:41`
- **`Web/Sayfalar/UrunDetaySayfasi.razor`** — Ürün detayı: görsel, fiyat, adet, sepete ekle, özellikler, uyumlu ürünler.
  Yukle() `:104` · SepeteEkle() `:106` · FavoriDegistir() `:117`
- **`Web/Sayfalar/UrunlerSayfasi.razor`** — Yönetim: ürün listesi, filtreler, kâr yüzdesi, en çok satanlar, ürün formu.
  Yukle() `:236` · Listele() `:239` · Temizle() `:246` · Bos() `:252` · CubukGenisligi() `:256` · KarSinifi() `:260` · YeniAc() `:267` · DuzenleAc() `:273` · StokGirisiAc() `:279` · Kaydet() `:287` · StokGirisiKaydet() `:310` · Sil() `:322`
