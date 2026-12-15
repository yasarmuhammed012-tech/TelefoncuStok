using TelefoncuStok.Domain;

namespace TelefoncuStok.Data;

// [KH-01b] Bos veritabanina demo kullanicilari, ornek urunleri ve gecmis satislari ekler.
// Yalnizca sentetik veri kullanilir (ornek.test adresleri ayrilmis test alan adidir).
public static class VeriTohumlayici
{
    public const string YoneticiEposta = "yonetici@ornek.test";
    public const string SaticiEposta = "satici@ornek.test";
    public const string MusteriEposta = "musteri@ornek.test";

    public static void Tohumla(StokDbContext db, string parolaHash, DateTime simdiUtc)
    {
        // Her demo hesap ayri kontrol edilir: eski bir veritabanina sonradan eklenen hesap (musteri) da gelir.
        (string Ad, string Eposta, Rol Rol)[] hesaplar =
        [
            ("Örnek Yönetici", YoneticiEposta, Rol.Yonetici),
            ("Örnek Satıcı", SaticiEposta, Rol.Satici),
            ("Örnek Müşteri", MusteriEposta, Rol.Musteri),
        ];
        foreach (var (ad, eposta, rol) in hesaplar)
            if (!db.Kullanicilar.Any(k => k.Eposta == eposta))
                db.Kullanicilar.Add(new Kullanici { AdSoyad = ad, Eposta = eposta, ParolaHash = parolaHash, Rol = rol, OlusturmaTarihi = simdiUtc });
        db.SaveChanges();

        if (db.Urunler.Any())
            return;

        var urunler = OrnekUrunler();
        db.Urunler.AddRange(urunler);
        db.SaveChanges();

        // Raporlar bos gorunmesin diye son iki haftaya dagilmis ornek satislar (stoklar zaten satis sonrasi hali).
        var satici = db.Kullanicilar.First(k => k.Rol == Rol.Satici);
        (int urun, int adet, int gunOnce)[] gecmis =
        [
            (0, 1, 13), (3, 2, 12), (5, 1, 11), (1, 1, 10), (7, 1, 9), (3, 1, 8), (8, 2, 7),
            (2, 1, 6), (5, 2, 5), (0, 1, 4), (6, 1, 3), (3, 3, 2), (1, 1, 1), (4, 1, 1), (7, 1, 0),
        ];
        foreach (var (i, adet, gunOnce) in gecmis)
        {
            var u = urunler[i];
            db.Satislar.Add(new Satis
            {
                UrunId = u.Id,
                UrunAdi = u.DetayBilgisi(),
                Kategori = u.Kategori,
                Adet = adet,
                BirimFiyat = u.SatisFiyati,
                BirimAlisFiyati = u.AlisFiyati,
                Tarih = simdiUtc.AddDays(-gunOnce).AddHours(-(i % 5)),
                SaticiId = satici.Id,
                SaticiAdi = satici.AdSoyad,
            });
        }
        db.SaveChanges();
    }

    public static List<Urun> OrnekUrunler() =>
    [
        new Telefon { Ad = "iPhone 15", Marka = "Apple", AlisFiyati = 42000, SatisFiyati = 49999, StokAdedi = 5, KritikStok = 2, DepolamaGb = 128, RamGb = 6, Renk = "Siyah" },
        new Telefon { Ad = "Galaxy A55", Marka = "Samsung", AlisFiyati = 15500, SatisFiyati = 18999, StokAdedi = 8, KritikStok = 3, DepolamaGb = 256, RamGb = 8, Renk = "Mavi" },
        new Telefon { Ad = "Redmi Note 13", Marka = "Xiaomi", AlisFiyati = 9800, SatisFiyati = 11999, StokAdedi = 2, KritikStok = 3, DepolamaGb = 256, RamGb = 8, Renk = "Yeşil" },
        new Kilif { Ad = "Şeffaf Kılıf", Marka = "Spigen", AlisFiyati = 150, SatisFiyati = 349, StokAdedi = 25, KritikStok = 5, UyumluModel = "iPhone 15", Malzeme = "Silikon" },
        new Kilif { Ad = "Deri Cüzdan Kılıf", Marka = "Generic", AlisFiyati = 120, SatisFiyati = 299, StokAdedi = 4, KritikStok = 5, UyumluModel = "Galaxy A55", Malzeme = "Deri" },
        new SarjAleti { Ad = "Hızlı Şarj Adaptörü", Marka = "Anker", AlisFiyati = 400, SatisFiyati = 749, StokAdedi = 12, KritikStok = 4, UyumluModel = "Type-C cihazlar", Watt = 20 },
        new SarjAleti { Ad = "Süper Hızlı Şarj", Marka = "Samsung", AlisFiyati = 650, SatisFiyati = 1199, StokAdedi = 3, KritikStok = 3, UyumluModel = "Samsung Galaxy", Watt = 45 },
        new Kulaklik { Ad = "Buds FE", Marka = "Samsung", AlisFiyati = 1800, SatisFiyati = 2499, StokAdedi = 6, KritikStok = 2, UyumluModel = "Bluetooth cihazlar", Kablosuz = true },
        new Kulaklik { Ad = "EarPods", Marka = "Apple", AlisFiyati = 700, SatisFiyati = 999, StokAdedi = 10, KritikStok = 3, UyumluModel = "Lightning", Kablosuz = false },
    ];
}
