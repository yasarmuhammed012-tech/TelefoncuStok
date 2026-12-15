# Mimari

## Katmanlar

```mermaid
flowchart LR
    D[Desktop<br/>Windows Forms] --> B
    W[Web<br/>Blazor WebAssembly] --> B
    T[Tests<br/>xUnit] --> B
    B[Business<br/>servisler, iş kuralları, yetki] --> V[Data<br/>EF Core, depolar]
    V --> M[Domain<br/>varlıklar, kurallar]
    V --> S[(SQLite / bellek içi)]
```

| Katman | Görevi | Bilmediği |
| --- | --- | --- |
| Domain | Varlıklar ve kendi kuralları (negatif fiyat olmaz, stoktan fazla düşülmez) | Veritabanı, arayüz |
| Data | Varlıkları veritabanına yazar ve okur (EF Core) | İş kuralları, yetki |
| Business | Yetki kontrolü, iş kuralları, raporlar | Hangi arayüzün kullanıldığı |
| Desktop / Web | Ekranlar; servisleri çağırır, hataları mesaja çevirir | SQL, kurallar |

Masaüstü ve web aynı `Servisler` sınıfını kullanır. Fark yalnızca veritabanındadır: masaüstü SQLite dosyası, web tarayıcı belleği.

## Sınıf yapısı

```mermaid
classDiagram
    class Urun {
      <<abstract>>
      -string _ad
      -decimal _alisFiyati
      +string Ad
      +decimal AlisFiyati
      +decimal SatisFiyati
      +int StokAdedi
      +int KritikStok
      +bool KritikMi
      +string Kategori
      +DetayBilgisi() string
      +StokDusur(adet)
      +StokEkle(adet)
    }
    class Telefon {
      +int DepolamaGb
      +int RamGb
      +string Renk
    }
    class Aksesuar {
      <<abstract>>
      +string UyumluModel
    }
    class Kilif {
      +string Malzeme
    }
    class SarjAleti {
      +int Watt
    }
    class Kulaklik {
      +bool Kablosuz
    }
    Urun <|-- Telefon
    Urun <|-- Aksesuar
    Aksesuar <|-- Kilif
    Aksesuar <|-- SarjAleti
    Aksesuar <|-- Kulaklik

    class Depo~T~ {
      +Listele()
      +Bul(id)
      +Ekle(varlik)
      +Sil(varlik)
      +Kaydet()
    }
    Depo~T~ <|-- UrunDeposu
    Depo~T~ <|-- SatisDeposu
    Depo~T~ <|-- KullaniciDeposu

    class Servisler
    Servisler --> KimlikServisi
    Servisler --> UrunServisi
    Servisler --> SatisServisi
    Servisler --> RaporServisi
    UrunServisi --> UrunDeposu
    SatisServisi --> UrunDeposu
    SatisServisi --> SatisDeposu
    SatisServisi --> UrunServisi
    RaporServisi --> SatisDeposu
```

## Nesne tabanlı programlama kavramları nerede?

| Kavram | Nerede | Açıklama |
| --- | --- | --- |
| Kapsülleme | `Domain/Urunler.cs` → `Urun` | Alanlar `private`. `set` blokları boş ad, negatif fiyat ve stok gibi hatalı değerleri engeller |
| Kalıtım | `Telefon : Urun`, `Kilif : Aksesuar : Urun` | Çok seviyeli kalıtım |
| Soyut sınıf | `Urun`, `Aksesuar` | `new Urun()` yapılamaz. `Kategori` alt sınıflarda tanımlanmak zorundadır |
| Çok biçimlilik | `DetayBilgisi()` (`virtual` / `override`) | Aynı çağrı her türde farklı metin üretir |
| Generic sınıf | `Data/Depolar.cs` → `Depo<T>` | Ortak ekle/sil/kaydet kodu tüm varlıklar için bir kez yazılır |
| Fabrika deseni | `UrunFabrikasi.Olustur(kategori)` | Kategori adından doğru alt sınıf üretilir |
| Olay (event) | `UrunServisi.KritikStokOlustu` | Servis formu tanımaz, yalnızca haber verir. Masaüstü ana formu bu olaya abone olur |
| Bağımlılık enjeksiyonu | `Business/Servisler.cs` | Servisler depoları constructor üzerinden alır |
| İstisna (exception) | `IsKuraliHatasi`, `YetkisizErisimHatasi` | Arayüzler yalnızca bu iki hatayı kullanıcıya mesaj olarak gösterir |
| Record | `RaporOzeti`, `SatisGrubu`, `KatalogUrunu`, `KartBilgisi` | Değişmeyen veri taşıyıcıları; `with` ile kopyası alınabilir |
| Salt okunur koleksiyon | `Sepet.Kalemler` (`IReadOnlyList`) | Sepet dışarıdan değiştirilemez; yalnızca `Ekle`, `AdetDegistir`, `Cikar` kuralları işletir |
| Durum makinesi | `Siparis.Ilerlet()`, `Siparis.IptalEt()` | Geçerli olmayan durum geçişini sipariş sınıfı kendisi engeller |

## Pazaryeri (çok dükkanlı yapı)

Her ürün, satış, sipariş ve çalışan bir `Dukkan`'a bağlıdır (`DukkanId`). Ayrım arayüzde değil **iş katmanında** yapılır: `OturumYoneticisi.CalisanDukkani()` çalışanın dükkanını verir, tüm sorgular bununla süzülür. `KendiDukkani(kayit.DukkanId)` başka dükkanın kaydına yapılan her okuma ve yazmayı reddeder. Müşteri vitrini (`Katalog`) tüm dükkanları dükkan adıyla gösterir. Sepet, sipariş anında dükkanlara göre gruplanır ve her dükkan için ayrı bir `Siparis` oluşur.

## Veritabanı

Tüm ürün türleri tek tabloda tutulur (**TPH, table-per-hierarchy**). `Tur` sütunu satırın hangi sınıfa ait olduğunu belirtir; türe özel sütunlar diğer türlerde boş kalır.

```mermaid
erDiagram
    Urunler {
        int Id PK
        string Tur "Telefon / Kilif / SarjAleti / Kulaklik"
        string Ad
        string Marka
        decimal AlisFiyati
        decimal SatisFiyati
        int StokAdedi
        int KritikStok
        int DepolamaGb "Telefon"
        int RamGb "Telefon"
        string Renk "Telefon"
        string UyumluModel "Aksesuar"
        string Malzeme "Kilif"
        int Watt "SarjAleti"
        bool Kablosuz "Kulaklik"
    }
    Satislar {
        int Id PK
        int UrunId FK "urun silinirse NULL"
        string UrunAdi
        string Kategori
        int Adet
        decimal BirimFiyat
        decimal BirimAlisFiyati
        datetime Tarih "UTC"
        int SaticiId
        string SaticiAdi
    }
    Kullanicilar {
        int Id PK
        string Eposta "benzersiz"
        string AdSoyad
        string ParolaHash "PBKDF2"
        int Rol
    }
    Urunler ||--o{ Satislar : "satılır"
    Kullanicilar ||--o{ Satislar : "satar"
```

- Satışta ürün adı ve alış fiyatı da kopyalanır. Böylece ürün sonradan silinse ya da fiyatı değişse bile eski raporlar doğru kalır.
- Satış kaydı ve stok düşümü **tek `SaveChanges`** ile yazılır. İşlem bölünmez: biri başarısız olursa ikisi de yazılmaz. Bu yöntem bellek içi veritabanında da çalışır.
- Şema değişiklikleri migration ile yapılır: VS Code'da **Run Task → migration ekle**.
