using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TelefoncuStok.Business;
using TelefoncuStok.Data;
using TelefoncuStok.Domain;

namespace TelefoncuStok.Tests;

// Testlerde saat elle ilerletilir; boylece tarihe bagli raporlar her calistirmada ayni sonucu verir.
public sealed class SahteSaat : TimeProvider
{
    public DateTimeOffset Simdi { get; set; } = new(2026, 12, 14, 12, 0, 0, TimeSpan.Zero);
    public override DateTimeOffset GetUtcNow() => Simdi;
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}

public enum VeritabaniTuru
{
    Sqlite,   // masaustu surumu
    BellekIci, // web surumu
}

// Her test icin ayri, bos bir veritabani ve hazir kurulmus servisler.
public sealed class TestOrtami : IDisposable
{
    private readonly SqliteConnection? _baglanti;

    public StokDbContext Db { get; }
    public SahteSaat Saat { get; } = new();
    public Servisler S { get; }

    public TestOrtami(VeritabaniTuru tur = VeritabaniTuru.Sqlite, bool demoVeri = true)
    {
        ParolaHasleyici.Tekrar = 1_000; // testler hizli calissin
        var secenekler = new DbContextOptionsBuilder<StokDbContext>();
        if (tur == VeritabaniTuru.Sqlite)
        {
            // Bellekte SQLite: baglanti acik kaldikca veritabani yasar. Gercek migration'lar uygulanir.
            _baglanti = new SqliteConnection("Data Source=:memory:");
            _baglanti.Open();
            Db = new StokDbContext(secenekler.UseSqlite(_baglanti).Options);
            Db.Database.Migrate();
        }
        else
        {
            Db = new StokDbContext(secenekler.UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        }

        if (demoVeri)
            Demo.Tohumla(Db, Saat);
        else
        {
            var hash = ParolaHasleyici.Hashle(Demo.Parola);
            Db.Dukkanlar.AddRange(
                new Dukkan { Id = Dukkan.Merkez, Ad = "Telefoncu Merkez" },
                new Dukkan { Id = Dukkan.DenizGsm, Ad = "Deniz GSM" });
            Db.Kullanicilar.AddRange(
                new Kullanici { AdSoyad = "Örnek Yönetici", Eposta = Demo.Yonetici, ParolaHash = hash, Rol = Rol.Yonetici, DukkanId = Dukkan.Merkez },
                new Kullanici { AdSoyad = "Örnek Satıcı", Eposta = Demo.Satici, ParolaHash = hash, Rol = Rol.Satici, DukkanId = Dukkan.Merkez },
                new Kullanici { AdSoyad = "Deniz GSM Yönetici", Eposta = Demo.DenizYonetici, ParolaHash = hash, Rol = Rol.Yonetici, DukkanId = Dukkan.DenizGsm },
                new Kullanici { AdSoyad = "Deniz GSM Satıcı", Eposta = Demo.DenizSatici, ParolaHash = hash, Rol = Rol.Satici, DukkanId = Dukkan.DenizGsm },
                new Kullanici { AdSoyad = "Örnek Müşteri", Eposta = Demo.Musteri, ParolaHash = hash, Rol = Rol.Musteri });
            Db.SaveChanges();
        }
        S = new Servisler(Db, Saat);
    }

    public void YoneticiGirisi() => S.Kimlik.GirisYap(Demo.Yonetici, Demo.Parola);

    public void SaticiGirisi() => S.Kimlik.GirisYap(Demo.Satici, Demo.Parola);

    public void MusteriGirisi() => S.Kimlik.GirisYap(Demo.Musteri, Demo.Parola);

    public void DenizYoneticiGirisi() => S.Kimlik.GirisYap(Demo.DenizYonetici, Demo.Parola);

    public void DenizSaticiGirisi() => S.Kimlik.GirisYap(Demo.DenizSatici, Demo.Parola);

    public static TeslimatBilgisi Teslimat => new("Atatürk Mah. Deneme Sok. No:1 Kadıköy İstanbul", "0555 123 45 67");

    public static KartBilgisi TestKarti => new("Örnek Müşteri", DemoOdeme.BasariliTestKarti, 12, 2030, "123");

    // Testlerde kullanilan, bilinen degerli bir telefon.
    public Telefon TelefonEkle(int stok = 5, int kritik = 2, decimal alis = 1000, decimal satis = 1500)
    {
        var t = new Telefon { Ad = "Test Telefon", Marka = "Marka", AlisFiyati = alis, SatisFiyati = satis, StokAdedi = stok, KritikStok = kritik, DepolamaGb = 128, RamGb = 8 };
        var acik = S.Oturum.Acik;
        if (!acik) YoneticiGirisi();
        S.Urunler.Ekle(t);
        if (!acik) S.Kimlik.CikisYap();
        return t;
    }

    // Degisikliklerin gercekten veritabanina yazildigini gormek icin izleyiciyi bosaltip yeniden okur.
    public Urun VeritabanindanOku(int id)
    {
        Db.ChangeTracker.Clear();
        return Db.Urunler.AsNoTracking().Single(u => u.Id == id);
    }

    public void Dispose()
    {
        Db.Dispose();
        _baglanti?.Dispose();
    }
}
