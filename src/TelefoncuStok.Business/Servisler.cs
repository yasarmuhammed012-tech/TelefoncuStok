using System.Reflection;
using Microsoft.EntityFrameworkCore;
using TelefoncuStok.Data;

namespace TelefoncuStok.Business;

// [KH-01] Arayuzlerin (masaustu ve web) kullandigi servisleri tek yerde olusturur ve birbirine baglar.
// Bagimlilik enjeksiyonu: her servis ihtiyac duydugu depoyu disaridan (constructor ile) alir.
public sealed class Servisler
{
    public OturumYoneticisi Oturum { get; }
    public KimlikServisi Kimlik { get; }
    public UrunServisi Urunler { get; }
    public SatisServisi Satis { get; }
    public RaporServisi Rapor { get; }
    public SiparisServisi Siparis { get; }
    public TimeProvider Saat { get; }

    public Servisler(StokDbContext db, TimeProvider saat)
    {
        var urunDeposu = new UrunDeposu(db);
        var satisDeposu = new SatisDeposu(db);
        var dukkanDeposu = new DukkanDeposu(db);
        Saat = saat;

        Oturum = new OturumYoneticisi();
        Kimlik = new KimlikServisi(new KullaniciDeposu(db), dukkanDeposu, Oturum);
        Urunler = new UrunServisi(urunDeposu, dukkanDeposu, Oturum);
        Satis = new SatisServisi(urunDeposu, satisDeposu, Urunler, Oturum, saat);
        Rapor = new RaporServisi(urunDeposu, satisDeposu, Urunler, Oturum, saat);
        Siparis = new SiparisServisi(new SiparisDeposu(db), urunDeposu, satisDeposu, dukkanDeposu, Urunler, Oturum, saat);
    }

    // [KH-11b] Kayit ol (saat buradan verilir; arayuzler zamanla ugrasmaz).
    public void KayitOl(string adSoyad, string eposta, string parola, string parolaTekrar) =>
        Kimlik.KayitOl(adSoyad, eposta, parola, parolaTekrar, Saat.GetUtcNow().UtcDateTime);
}

public static class Demo
{
    // Demo hesaplarin parolasi (yalnizca sentetik veri).
    public const string Parola = "Demo1234";
    public const string Yonetici = VeriTohumlayici.YoneticiEposta;
    public const string Satici = VeriTohumlayici.SaticiEposta;
    public const string Musteri = VeriTohumlayici.MusteriEposta;
    public const string DenizYonetici = VeriTohumlayici.DenizYoneticiEposta;
    public const string DenizSatici = VeriTohumlayici.DenizSaticiEposta;

    public static void Tohumla(StokDbContext db, TimeProvider saat) =>
        VeriTohumlayici.Tohumla(db, ParolaHasleyici.Hashle(Parola), saat.GetUtcNow().UtcDateTime);
}

// [KH-01a] Masaustu surumunun veritabani: %LOCALAPPDATA%\TelefoncuStok\stok.db
public static class UygulamaBaslatici
{
    public static string VeritabaniYolu()
    {
        var klasor = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TelefoncuStok");
        Directory.CreateDirectory(klasor);
        return Path.Combine(klasor, "stok.db");
    }

    public static StokDbContext ContextOlustur() =>
        new(new DbContextOptionsBuilder<StokDbContext>().UseSqlite($"Data Source={VeritabaniYolu()}").Options);

    public static void Baslat(TimeProvider saat)
    {
        using var db = ContextOlustur();
        db.Database.Migrate(); // tablolari olusturur ya da yeni migration'lari uygular
        Demo.Tohumla(db, saat);
    }
}

// Surum numarasi Directory.Build.props icindeki <Version> alanindan gelir.
public static class UygulamaSurumu
{
    public static string Metin { get; } = "v" + (typeof(UygulamaSurumu).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0")
        .Split('+')[0];
}
