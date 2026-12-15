# Kod haritası: hangi kod neyi çalıştırır?

Bu belge "yeni ürünü hangi kod ekliyor?", "satışta stok nerede düşüyor?" gibi soruları cevaplamak için hazırlandı. Her işlem için bir butona basıldığı andan veritabanına yazılana kadar **çalışan kodlar sırayla** listelenir.

- **Dosya:satır** sütunu kodun yerini gösterir. Yollar `src/TelefoncuStok.` klasöründen sonrasıdır: `Business/UrunServisi.cs:73` = `src/TelefoncuStok.Business/UrunServisi.cs` dosyasının 73. satırı.
- **Çalışan kod** sütunu o satırdaki kodun kendisidir.
- VS Code'da bir satıra gitmek için **Ctrl+P** ile dosya adını yaz, sonuna `:73` ekle (örnek: `UrunServisi.cs:73`).
- Kodda `[KH-04c]` gibi etiketler var. **Ctrl+Shift+F** ile `KH-04` aratınca bir akışın geçtiği bütün yerler çıkar.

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
| **Yeni ürünü hangi kod ekler?** | `UrunServisi.Ekle()` → `Depo<T>.Ekle()` | `Business/UrunServisi.cs:73`, `Data/Depolar.cs:17` |
| Kategoriye göre doğru sınıfı kim üretir? | `UrunFabrikasi.Olustur()` | `Domain/Urunler.cs:164` |
| Ürünü kim günceller? | `UrunServisi.Guncelle()` → `UrunDeposu.Guncelle()` | `Business/UrunServisi.cs:84`, `Data/Depolar.cs:62` |
| Ürünü kim siler? | `UrunServisi.Sil()` → `Depo<T>.Sil()` | `Business/UrunServisi.cs:96`, `Data/Depolar.cs:28` |
| Stok girişini (mal kabulü) kim yapar? | `UrunServisi.StokGirisi()` → `Urun.StokEkle()` | `Business/UrunServisi.cs:105`, `Domain/Urunler.cs:91` |
| Satışı kim yapar? | `SatisServisi.SatisYap()` | `Business/SatisServisi.cs:19` |
| Satışta stok nerede düşer? | `Urun.StokDusur()` | `Domain/Urunler.cs:81` |
| Zararına fiyatı kim engeller? | `UrunServisi.KurallariDenetle()` | `Business/UrunServisi.cs:127` |
| Satıcının maliyet altı satışını kim engeller? | `SatisServisi.SatisYap()` içindeki kontrol | `Business/SatisServisi.cs:29` |
| Kritik stok uyarısını kim verir? | `KritikStokDenetle()` olayı tetikler, `AnaForm.KritikStokOlustu()` gösterir | `Business/UrunServisi.cs:121`, `Desktop/AnaForm.cs:77` |
| Bir ürün ne zaman "kritik" sayılır? | `Urun.KritikMi` (stok ≤ kritik seviye) | `Domain/Urunler.cs:70` |
| Arama nerede yapılır? | `UrunServisi.Filtrele()` | `Business/UrunServisi.cs:50` |
| Raporları kim hesaplar? | `RaporServisi.Ozet()` ve diğerleri | `Business/RaporServisi.cs:31` |
| Kim hangi işlemi yapabilir (yetki)? | `OturumYoneticisi.YoneticiGerekli()` vb. | `Business/Oturum.cs:72` |
| Bir dükkan başka dükkanın verisini neden göremez? | `OturumYoneticisi.KendiDukkani()` | `Business/Oturum.cs:45` |
| Müşteri kaydını kim yapar? | `KimlikServisi.KayitOl()` | `Business/Oturum.cs:131` |
| Sepete eklemeyi kim yapar? | `Sepet.Ekle()` | `Domain/Siparisler.cs:25` |
| Siparişi kim oluşturur? | `SiparisServisi.SiparisVer()` | `Business/SiparisServisi.cs:74` |
| Kart (demo) nerede denetlenir? | `DemoOdeme.Onayla()` | `Business/SiparisServisi.cs:19` |
| Sipariş durumunu kim ilerletir? | `SiparisServisi.Ilerlet()` → `Siparis.Ilerlet()` | `Business/SiparisServisi.cs:167`, `Domain/Siparisler.cs:88` |
| Sipariş iptalinde stok nasıl geri gelir? | `SiparisServisi.IptalEt()` → `Urun.StokEkle()` | `Business/SiparisServisi.cs:178` |
| Veritabanına yazma tek yerden mi olur? | Evet: `Depo<T>.Kaydet()` → `SaveChanges()` | `Data/Depolar.cs:39` |
| Hata mesajı ekrana nasıl gelir? | `Dene()` hatayı yakalar | `Desktop/Arayuz.cs:11`, `Web/Arayuz.cs:131` |
| Ürün görseli nereden gelir? | `Urun.Gorsel` alanı, vitrinde `<img>` | `Domain/Urunler.cs:57`, `Web/Sayfalar/MagazaSayfasi.razor:40` |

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
| 7 | `Web/App.razor:139` | `public void GirisYapildi()` | Web: çalışan yönetim paneline, müşteri mağazaya gider |

### 3.3 Ürün listesi ve arama `[KH-02]` `[KH-03]`

| # | Dosya:satır | Çalışan kod | Ne yapar |
| --- | --- | --- | --- |
| 1a | `Desktop/UrunlerSekmesi.cs:37` | `_arama.TextChanged += (_, _) => Yenile();` | Masaüstü: her harf yazılınca liste yenilenir |
| 1b | `Web/Sayfalar/UrunlerSayfasi.razor:148` | `Dene(() => _urunler = S.Urunler.Listele(_arama, _kategori.Length == 0 ? null : _kategori));` | Web: liste yenileme |
| 2 | `Business/UrunServisi.cs:32` | `public List<Urun> Listele(string? arama = null, string? kategori = null) =>` | Servis |
| 3 | `Business/UrunServisi.cs:33` | `Filtrele(depo.Dukkanin(oturum.CalisanDukkani()), arama, kategori);` | Yalnızca giriş yapanın dükkanının ürünleri alınır |
| 4 | `Data/Depolar.cs:56` | `public List<Urun> Dukkanin(int dukkanId) =>` | Veritabanından o dükkanın ürünleri |
| 5 | `Business/UrunServisi.cs:50` | `private static List<Urun> Filtrele(List<Urun> urunler, string? arama, string? kategori)` | Ad, marka, uyumlu modele göre Türkçe harf duyarsız arama ve sıralama |
| 6 | `Desktop/UrunlerSekmesi.cs:91` | `if (u.KritikMi)` | Masaüstü: kritik ürün satırı kırmızı boyanır |

### 3.4 Yeni ürün ekleme `[KH-04]` (yalnızca yönetici)

**Masaüstü**

| # | Dosya:satır | Çalışan kod | Ne yapar |
| --- | --- | --- | --- |
| 1 | `Desktop/UrunlerSekmesi.cs:49` | `yeni.Click += (_, _) => YeniUrun();` | "+ Yeni ürün" butonuna basılır |
| 2 | `Desktop/UrunlerSekmesi.cs:118` | `using var form = new UrunForm(_s.Urunler, null);` | Boş ürün formu açılır (`null` = yeni ürün) |
| 3 | `Desktop/UrunForm.cs:50` | `_kategori.SelectedIndexChanged += (_, _) => AlanlariGoster();` | Kategori seçilince o türün alanları görünür (RAM, Watt, malzeme…) |
| 4 | `Desktop/UrunForm.cs:70` | `kaydet.Click += (_, _) => Kaydet();` | "Kaydet" butonu |
| 5 | `Desktop/UrunForm.cs:178` | `var urun = FormdanNesneye();` | Formdaki değerlerden nesne oluşturulur |
| 6 | `Desktop/UrunForm.cs:148` | `var u = UrunFabrikasi.Olustur((string)_kategori.SelectedItem!);` | Fabrika, kategoriye göre doğru sınıfı üretir |
| 7 | `Desktop/UrunForm.cs:180` | `_urunler.Ekle(urun);` | Servise gönderilir → **ortak adımlar** |

**Web**

| # | Dosya:satır | Çalışan kod | Ne yapar |
| --- | --- | --- | --- |
| 1 | `Web/Sayfalar/UrunlerSayfasi.razor:20` | `<button class="birincil sag" @onclick="YeniAc">+ Yeni ürün</button>` | "+ Yeni ürün" butonu |
| 2 | `Web/Sayfalar/UrunlerSayfasi.razor:153` | `_taslak = new UrunTaslagi();` | Boş taslak, form görünür |
| 3 | `Web/Sayfalar/UrunlerSayfasi.razor:47` | `@if (_taslak.Kategori == Kategoriler.Telefon)` | Kategoriye göre alanlar görünür |
| 4 | `Web/Sayfalar/UrunlerSayfasi.razor:71` | `<button class="birincil" @onclick="Kaydet">Kaydet</button>` | "Kaydet" butonu |
| 5 | `Web/Sayfalar/UrunlerSayfasi.razor:176` | `kayit = taslak.Urune();` | Taslaktan nesne oluşturulur |
| 6 | `Web/Arayuz.cs:97` | `var u = UrunFabrikasi.Olustur(Kategori);` | Fabrika, doğru sınıfı üretir |
| 7 | `Web/Sayfalar/UrunlerSayfasi.razor:178` | `S.Urunler.Ekle(kayit);` | Servise gönderilir → **ortak adımlar** |

**Ortak adımlar (iki sürüm aynı)**

| # | Dosya:satır | Çalışan kod | Ne yapar |
| --- | --- | --- | --- |
| 8 | `Domain/Urunler.cs:164` | `public static Urun Olustur(string kategori) => kategori switch` | "Telefon" → `new Telefon()`, "Kılıf" → `new Kilif()`… |
| 9 | `Business/UrunServisi.cs:73` | `public Urun Ekle(Urun urun)` | **Yeni ürünü ekleyen servis metodu** |
| 10 | `Business/UrunServisi.cs:75` | `oturum.YoneticiGerekli();` | Yönetici değilse durur: "Bu işlemi yalnızca yönetici yapabilir." |
| 11 | `Business/UrunServisi.cs:76` | `KurallariDenetle(urun);` | Kurallar denetlenir |
| 12 | `Business/UrunServisi.cs:129` | `if (urun.SatisFiyati < urun.AlisFiyati)` | Kural 1: satış fiyatı alıştan düşük olamaz |
| 13 | `Business/UrunServisi.cs:131` | `if (urun is Telefon t && (t.DepolamaGb <= 0 \|\| t.RamGb <= 0))` | Kural 2: telefonda depolama ve RAM zorunlu |
| 14 | `Business/UrunServisi.cs:77` | `urun.DukkanId = oturum.CalisanDukkani();` | Ürün, ekleyen yöneticinin dükkanına bağlanır |
| 15 | `Business/UrunServisi.cs:78` | `depo.Ekle(urun);` | Depoya verilir |
| 16 | `Data/Depolar.cs:19` | `Db.Set<T>().Add(varlik);` | EF Core'a "yeni kayıt" olarak eklenir |
| 17 | `Data/Depolar.cs:43` | `Db.SaveChanges();` | **Veritabanına yazılır (INSERT)** |
| 18 | `Business/UrunServisi.cs:79` | `KritikStokDenetle(urun);` | Stok kritikse uyarı olayı tetiklenir (bkz. 3.9) |

> Ad alanının boş olmaması gibi kurallar nesnenin kendi içindedir. `Domain/Urunler.cs` dosyasında `Ad` özelliğinin `set` bloğu boş adı reddeder (kapsülleme).

### 3.5 Ürün düzenleme `[KH-05]` (yalnızca yönetici)

| # | Dosya:satır | Çalışan kod | Ne yapar |
| --- | --- | --- | --- |
| 1a | `Desktop/UrunlerSekmesi.cs:128` | `using var form = new UrunForm(_s.Urunler, u);` | Masaüstü: "Düzenle" ya da satıra çift tık; form ürünle dolu açılır |
| 1b | `Web/Sayfalar/UrunlerSayfasi.razor:159` | `_taslak = UrunTaslagi.Olustur(u);` | Web: "Düzenle" |
| 2a | `Desktop/UrunForm.cs:182` | `_urunler.Guncelle(urun);` | Kaydet (masaüstü) |
| 2b | `Web/Sayfalar/UrunlerSayfasi.razor:180` | `S.Urunler.Guncelle(kayit);` | Kaydet (web) |
| 3 | `Business/UrunServisi.cs:84` | `public void Guncelle(Urun urun)` | Servis: yönetici mi, kurallar uygun mu |
| 4 | `Business/UrunServisi.cs:89` | `oturum.KendiDukkani(mevcut.DukkanId);` | Başka dükkanın ürünüyse reddedilir |
| 5 | `Data/Depolar.cs:62` | `public void Guncelle(Urun yeni)` | Depo |
| 6 | `Data/Depolar.cs:66` | `throw new IsKuraliHatasi("Ürünün kategorisi değiştirilemez.");` | Telefon kılıfa dönüştürülemez |
| 7 | `Data/Depolar.cs:69` | `Db.Entry(mevcut).CurrentValues.SetValues(yeni);` | Yeni değerler kayda aktarılır, sonra `Kaydet()` (UPDATE) |

### 3.6 Ürün silme `[KH-06]` (yalnızca yönetici)

| # | Dosya:satır | Çalışan kod | Ne yapar |
| --- | --- | --- | --- |
| 1a | `Desktop/UrunlerSekmesi.cs:152` | `if (cevap == DialogResult.Yes && Arayuz.Dene(() => _s.Urunler.Sil(u.Id)))` | Masaüstü: onay sorulur, "Evet" ise silinir |
| 1b | `Web/Sayfalar/UrunlerSayfasi.razor:208` | `if (!Dene(() => S.Urunler.Sil(id)))` | Web: "Sil → Evet" |
| 2 | `Business/UrunServisi.cs:96` | `public void Sil(int id)` | Yönetici mi, kendi dükkanının ürünü mü |
| 3 | `Data/Depolar.cs:30` | `Db.Set<T>().Remove(varlik);` | Kayıt silinir (DELETE). Geçmiş satışlar kalır, `UrunId` boşalır |

### 3.7 Stok girişi (mal kabulü) `[KH-10]` (yalnızca yönetici)

| # | Dosya:satır | Çalışan kod | Ne yapar |
| --- | --- | --- | --- |
| 1a | `Desktop/UrunlerSekmesi.cs:141` | `if (Arayuz.Dene(() => _s.Urunler.StokGirisi(u.Id, adet.Value)))` | Masaüstü: "Stok girişi", gelen adet sorulur |
| 1b | `Web/Sayfalar/UrunlerSayfasi.razor:196` | `if (!Dene(() => S.Urunler.StokGirisi(urun.Id, _gelenAdet)))` | Web: "Stok +" |
| 2 | `Business/UrunServisi.cs:105` | `public void StokGirisi(int id, int adet)` | Yetki ve dükkan kontrolü |
| 3 | `Domain/Urunler.cs:91` | `public void StokEkle(int adet)` | Adet 0'dan büyükse stok artar |
| 4 | `Business/UrunServisi.cs:111` | `depo.Kaydet();` | Veritabanına yazılır |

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
| 7 | `Domain/Urunler.cs:85` | `if (adet > StokAdedi)` | Stok yetmezse hata; hiçbir şey değişmez |
| 8 | `Domain/Urunler.cs:87` | `StokAdedi -= adet;` | **Stok burada düşer** |
| 9 | `Business/SatisServisi.cs:34` | `var satis = new Satis` | Satış kaydı hazırlanır (fiyat, alış fiyatı, satıcı, tarih) |
| 10 | `Business/SatisServisi.cs:47` | `satislar.Ekle(satis);` | Satış kaydı ve yeni stok **tek `SaveChanges`** ile yazılır: ya ikisi birden ya hiçbiri |
| 11 | `Business/SatisServisi.cs:49` | `urunServisi.KritikStokDenetle(urun);` | Stok kritikse uyarı (bkz. 3.9) |

### 3.9 Kritik stok uyarısı `[KH-08]`

| # | Dosya:satır | Çalışan kod | Ne yapar |
| --- | --- | --- | --- |
| 1 | `Business/UrunServisi.cs:27` | `public event EventHandler<KritikStokEventArgs>? KritikStokOlustu;` | **Olay (event)** tanımı |
| 2 | `Desktop/AnaForm.cs:72` | `servisler.Urunler.KritikStokOlustu += KritikStokOlustu;` | Ana pencere olaya abone olur |
| 3 | `Business/UrunServisi.cs:123` | `if (urun.KritikMi)` | Ekleme, güncelleme, satış ve siparişten sonra denetlenir |
| 4 | `Domain/Urunler.cs:70` | `public bool KritikMi => StokAdedi <= KritikStok;` | Kritik = stok ≤ kritik seviye |
| 5 | `Business/UrunServisi.cs:124` | `KritikStokOlustu?.Invoke(this, new KritikStokEventArgs(urun));` | Olay tetiklenir: abone olan herkese haber gider |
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
| 4 | `Data/Depolar.cs:77` | `public List<Satis> Araliktakiler(DateTime basUtc, DateTime bitUtc, int dukkanId) =>` | Veritabanı sorgusu |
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
| 1 | `Web/Sayfalar/MagazaSayfasi.razor:77` | `_urunler = S.Urunler.Katalog(_arama, _kategori, _dukkanId);` | Vitrin yüklenir (giriş gerekmez) |
| 2 | `Business/UrunServisi.cs:41` | `public List<KatalogUrunu> Katalog(string? arama = null, string? kategori = null, int? dukkanId = null)` | Tüm dükkanların ürünleri; alış fiyatı dışarı verilmez |
| 3 | `Web/Sayfalar/MagazaSayfasi.razor:95` | `if (Dene(() => Sepet.Ekle(u.Id, $"{u.Marka} {u.Ad}".Trim(), u.Fiyat, 1, u.Stok, u.DukkanAdi)))` | "Sepete ekle" butonu |
| 4 | `Domain/Siparisler.cs:25` | `public void Ekle(int urunId, string urunAdi, decimal birimFiyat, int adet, int azamiAdet, string dukkanAdi = "")` | Sepet sınıfı |
| 5 | `Domain/Siparisler.cs:31` | `if (yeniAdet > azamiAdet)` | Sepetteki adet stoğu geçemez |

### 3.13 Müşteri: sipariş verme `[KH-11d]`

| # | Dosya:satır | Çalışan kod | Ne yapar |
| --- | --- | --- | --- |
| 1 | `Web/Sayfalar/SepetSayfasi.razor:70` | `private void OdemeyeGec()` | "Ödemeye geç": giriş yoksa giriş sayfasına yollar, sepet korunur |
| 2 | `Web/Sayfalar/OdemeSayfasi.razor:101` | `var tamam = Dene(() => olusan = S.Siparis.SiparisVer(Sepet,` | "Siparişi onayla" |
| 3 | `Business/SiparisServisi.cs:74` | `public List<Siparis> SiparisVer(Sepet sepet, TeslimatBilgisi teslimat, KartBilgisi kart)` | **Siparişi oluşturan servis metodu** |
| 4 | `Business/SiparisServisi.cs:76` | `oturum.MusteriGerekli();` | Yalnızca müşteri hesabı |
| 5 | `Business/SiparisServisi.cs:88` | `var odeme = DemoOdeme.Onayla(kart, simdi);` | Demo kart denetimi (Luhn, son kullanma, CVC). Para çekilmez |
| 6 | `Business/SiparisServisi.cs:99` | `urun.StokDusur(kalem.Adet);` | Her kalem için stok düşer |
| 7 | `Business/SiparisServisi.cs:102` | `if (!dukkanSiparisleri.TryGetValue(urun.DukkanId, out var grup))` | Kalemler dükkana göre gruplanır: her dükkana ayrı sipariş |
| 8 | `Business/SiparisServisi.cs:145` | `urunler.DegisiklikleriAt();` | Bir kalemde hata olursa önceki stok düşüşleri geri alınır |
| 9 | `Business/SiparisServisi.cs:149` | `siparisler.Ekle(dukkanSiparisleri.Values);` | Siparişler, kalemler, satış kayıtları ve stoklar |
| 10 | `Data/Depolar.cs:112` | `Kaydet();` | …tek `SaveChanges` ile yazılır |
| 11 | `Business/SiparisServisi.cs:150` | `sepet.Bosalt();` | Sepet boşaltılır |

### 3.14 Sipariş ilerletme ve iptal `[KH-11g]` `[KH-11h]`

| # | Dosya:satır | Çalışan kod | Ne yapar |
| --- | --- | --- | --- |
| 1a | `Desktop/SiparislerSekmesi.cs:31` | `_ilerlet.Click += (_, _) => Islem(id => _siparisler.Ilerlet(id), null);` | Masaüstü: "İlerlet" |
| 1b | `Web/Sayfalar/SiparislerSayfasi.razor:54` | `if (!Dene(() => S.Siparis.Ilerlet(id)))` | Web: "→ Hazırlanıyor" gibi buton |
| 2 | `Business/SiparisServisi.cs:171` | `oturum.KendiDukkani(siparis.DukkanId);` | Yalnızca siparişin dükkanı |
| 3 | `Domain/Siparisler.cs:92` | `Durum += 1;` | Alındı → Hazırlanıyor → Kargoda → Teslim edildi |
| 4a | `Web/Sayfalar/SiparislerimSayfasi.razor:41` | `private void IptalEt(int id)` | Müşteri iptali (dükkan iptali: `SiparislerSayfasi.razor:62`) |
| 4b | `Business/SiparisServisi.cs:184` | `if (siparis.MusteriId != oturum.KullaniciId)` | Müşteri yalnızca kendi siparişini iptal eder |
| 5 | `Domain/Siparisler.cs:99` | `Durum = SiparisDurumu.Iptal;` | Durum "İptal" olur (kargodaysa olmaz) |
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

---

## 4. Hata mesajı ekrana nasıl gelir?

Kurallar servislerde ve nesnelerde `throw` ile hata fırlatır. Ekran bu hatayı `Dene()` ile yakalar:

| Dosya:satır | Çalışan kod | Ne yapar |
| --- | --- | --- |
| `Domain/Urunler.cs:86` | `throw new IsKuraliHatasi($"Yetersiz stok: '{Ad}' için stokta {StokAdedi} adet var, {adet} adet istendi.");` | Örnek: kural ihlali |
| `Desktop/Arayuz.cs:18` | `catch (IsKuraliHatasi hata)` | Masaüstü yakalar… |
| `Desktop/Arayuz.cs:20` | `MessageBox.Show(hata.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);` | …mesaj kutusunda gösterir |
| `Web/Arayuz.cs:140` | `catch (IsKuraliHatasi h)` | Web yakalar… |
| `Web/Arayuz.cs:142` | `Hata = h.Message;` | …sayfadaki kırmızı kutuda gösterir |

---

## 5. Nesne tabanlı programlama kavramları nerede?

| Kavram | Nerede | Dosya:satır |
| --- | --- | --- |
| **Soyut sınıf (abstraction)** | `Urun` doğrudan `new` ile oluşturulamaz | `Domain/Urunler.cs:9` |
| **Kalıtım (inheritance)** | `Telefon : Urun`, `Aksesuar : Urun`, `Kilif : Aksesuar` (çok seviyeli) | `Domain/Urunler.cs:102`, `:115`, `:123` |
| **Kapsülleme (encapsulation)** | Alanlar `private`; hatalı değer `set` bloğunda engellenir | `Domain/Urunler.cs:11` |
| **Soyut üye** | Her alt sınıf `Kategori`'yi yazmak zorunda | `Domain/Urunler.cs:75` |
| **Çok biçimlilik (polymorphism)** | `DetayBilgisi()` her sınıfta farklı çalışır (`virtual` / `override`) | `Domain/Urunler.cs:78`, `:110` |
| **Fabrika deseni** | Kategori adından doğru nesne | `Domain/Urunler.cs:164` |
| **Olay (event) / gözlemci** | Kritik stok uyarısı | `Business/UrunServisi.cs:27` |
| **Generic sınıf** | Ortak depo `Depo<T>` | `Data/Depolar.cs:8` |
| **Durum makinesi** | Sipariş durumları | `Domain/Siparisler.cs:88` |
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
| `GorselTestleri.cs` | iPhone kataloğu, görsel dosyaları ve kaynakları |
| `UctanUcaTestleri.cs` | Bütün akış hem SQLite hem bellek içi veritabanında |

> Satır numaraları v0.3.1 koduna göredir. Kod değişirse numaralar kayabilir; o zaman `KH` etiketini ya da metot adını Ctrl+Shift+F ile aratın.
