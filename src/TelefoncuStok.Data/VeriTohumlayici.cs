using TelefoncuStok.Domain;

namespace TelefoncuStok.Data;

// [KH-01b] Bos veritabanina dukkanlari, demo hesaplari, ornek urunleri ve gecmis satislari ekler.
// Her parca ayri kontrol edilir; boylece eski bir veritabanina sonradan eklenen parcalar
// (musteri hesabi, Deniz GSM) da gelir, var olan veriye dokunulmaz.
// Yalnizca sentetik veri kullanilir (ornek.test adresleri ayrilmis test alan adidir).
public static class VeriTohumlayici
{
    public const string YoneticiEposta = "yonetici@ornek.test";
    public const string SaticiEposta = "satici@ornek.test";
    public const string MusteriEposta = "musteri@ornek.test";
    public const string DenizYoneticiEposta = "deniz.yonetici@ornek.test";
    public const string DenizSaticiEposta = "deniz.satici@ornek.test";

    public static void Tohumla(StokDbContext db, string parolaHash, DateTime simdiUtc)
    {
        DukkanlariEkle(db, simdiUtc);
        HesaplariEkle(db, parolaHash, simdiUtc);

        if (!db.Urunler.Any(u => u.DukkanId == Dukkan.Merkez))
            UrunleriVeSatislariEkle(db, Dukkan.Merkez, MerkezUrunleri(), SaticiEposta, simdiUtc,
            [
                (0, 1, 13), (3, 2, 12), (5, 1, 11), (1, 1, 10), (7, 1, 9), (3, 1, 8), (8, 2, 7),
                (2, 1, 6), (5, 2, 5), (0, 1, 4), (6, 1, 3), (3, 3, 2), (1, 1, 1), (4, 1, 1), (7, 1, 0),
            ]);

        if (!db.Urunler.Any(u => u.DukkanId == Dukkan.DenizGsm))
            UrunleriVeSatislariEkle(db, Dukkan.DenizGsm, DenizGsmUrunleri(), DenizSaticiEposta, simdiUtc,
            [
                (92, 2, 12), (50, 1, 10), (94, 1, 9), (9, 1, 7), (95, 2, 6), (65, 2, 4), (92, 1, 2), (94, 1, 1), (93, 1, 0),
            ]);
    }

    private static void DukkanlariEkle(StokDbContext db, DateTime simdiUtc)
    {
        (int Id, string Ad, string Aciklama)[] dukkanlar =
        [
            (Dukkan.Merkez, "Telefoncu Merkez", "Telefon ve aksesuarda geniş seçenek."),
            (Dukkan.DenizGsm, "Deniz GSM", "Uygun fiyatlı telefonlar ve hızlı şarj ürünleri."),
        ];
        foreach (var (id, ad, aciklama) in dukkanlar)
            if (!db.Dukkanlar.Any(d => d.Id == id))
                db.Dukkanlar.Add(new Dukkan { Id = id, Ad = ad, Aciklama = aciklama, OlusturmaTarihi = simdiUtc });
        db.SaveChanges();
    }

    private static void HesaplariEkle(StokDbContext db, string parolaHash, DateTime simdiUtc)
    {
        (string Ad, string Eposta, Rol Rol, int? DukkanId)[] hesaplar =
        [
            ("Örnek Yönetici", YoneticiEposta, Rol.Yonetici, Dukkan.Merkez),
            ("Örnek Satıcı", SaticiEposta, Rol.Satici, Dukkan.Merkez),
            ("Deniz GSM Yönetici", DenizYoneticiEposta, Rol.Yonetici, Dukkan.DenizGsm),
            ("Deniz GSM Satıcı", DenizSaticiEposta, Rol.Satici, Dukkan.DenizGsm),
            ("Örnek Müşteri", MusteriEposta, Rol.Musteri, null),
        ];
        foreach (var (ad, eposta, rol, dukkanId) in hesaplar)
            if (!db.Kullanicilar.Any(k => k.Eposta == eposta))
                db.Kullanicilar.Add(new Kullanici { AdSoyad = ad, Eposta = eposta, ParolaHash = parolaHash, Rol = rol, DukkanId = dukkanId, OlusturmaTarihi = simdiUtc });

        // Pazaryeri oncesi veritabanlarindaki dukkansiz calisanlar ilk dukkana baglanir.
        foreach (var calisan in db.Kullanicilar.Where(k => k.Rol != Rol.Musteri && k.DukkanId == null))
            calisan.DukkanId = Dukkan.Merkez;
        db.SaveChanges();
    }

    private static void UrunleriVeSatislariEkle(StokDbContext db, int dukkanId, List<Urun> urunler, string saticiEposta,
        DateTime simdiUtc, (int Urun, int Adet, int GunOnce)[] gecmis)
    {
        foreach (var u in urunler)
            u.DukkanId = dukkanId;
        db.Urunler.AddRange(urunler);
        db.SaveChanges();

        // Raporlar bos gorunmesin diye son iki haftaya dagilmis ornek satislar (stoklar zaten satis sonrasi hali).
        var satici = db.Kullanicilar.First(k => k.Eposta == saticiEposta);
        foreach (var (i, adet, gunOnce) in gecmis)
        {
            var u = urunler[i];
            db.Satislar.Add(new Satis
            {
                UrunId = u.Id,
                DukkanId = dukkanId,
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

    public static List<Urun> MerkezUrunleri() =>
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

    // [KH-13c] Deniz GSM: iPhone 11'den 18'e (her nesilde duz, Pro ve Pro Max; duz iPhone 18 henuz cikmadi),
    // her telefona 3 farkli kilif ve birkac diger urun. Siralama onemli: gecmis satislar sira numarasiyla baglanir.
    //  0-22 telefonlar, 23-91 kiliflar (telefon n'in kiliflari 23+3n..23+3n+2), 92 Redmi 13C, 93 Galaxy S24, 94 GaN sarj, 95 Redmi Buds 6
    public static List<Urun> DenizGsmUrunleri()
    {
        List<Urun> urunler = [];
        urunler.AddRange(IPhonelar.Select(i => new Telefon
        {
            Ad = i.Model, Marka = "Apple", AlisFiyati = i.Alis, SatisFiyati = i.Satis, StokAdedi = i.Stok, KritikStok = 2,
            DepolamaGb = i.DepolamaGb, RamGb = i.RamGb, Renk = i.Renk, Gorsel = $"gorseller/{i.Dosya}.jpg",
        }));
        for (var n = 0; n < IPhonelar.Length; n++)
        {
            var i = IPhonelar[n];
            var maxMi = i.Model.Contains("Max");
            for (var s = 0; s < 3; s++)
            {
                var stil = ModelinKilifStilleri(n)[s];
                var (ad, marka, malzeme, alis, satis) = KilifStilleri[stil];
                urunler.Add(new Kilif
                {
                    Ad = ad, Marka = marka, Malzeme = malzeme, UyumluModel = i.Model,
                    AlisFiyati = alis + (maxMi ? 30 : 0), SatisFiyati = satis + (maxMi ? 50 : 0),
                    StokAdedi = 5 + (n * 3 + s) % 8, KritikStok = 3,
                    Gorsel = stil == "silikon" ? $"gorseller/kilif-{i.Dosya}.svg" : $"gorseller/kilif-{i.Dosya}-{stil}.svg",
                });
            }
        }

        // iPhone 17 silikon kilifi icin cizim yerine gercek fotograf var (Apple silikon kilif).
        var kilif17 = (Kilif)urunler.First(u => u is Kilif k && k.UyumluModel == "iPhone 17" && k.Gorsel!.EndsWith("kilif-iphone-17.svg"));
        (kilif17.Ad, kilif17.Marka, kilif17.Gorsel) = ("MagSafe Silikon Kılıf", "Apple", "gorseller/kilif-iphone-17.jpg");
        kilif17.AlisFiyati = 1200;
        kilif17.SatisFiyati = 1999;

        urunler.AddRange(
        [
            new Telefon { Ad = "Redmi 13C", Marka = "Xiaomi", AlisFiyati = 4800, SatisFiyati = 5999, StokAdedi = 10, KritikStok = 3, DepolamaGb = 128, RamGb = 4, Renk = "Siyah" },
            new Telefon { Ad = "Galaxy S24", Marka = "Samsung", AlisFiyati = 36000, SatisFiyati = 42999, StokAdedi = 2, KritikStok = 2, DepolamaGb = 256, RamGb = 8, Renk = "Gri" },
            new SarjAleti { Ad = "GaN Hızlı Şarj", Marka = "Baseus", AlisFiyati = 700, SatisFiyati = 1299, StokAdedi = 6, KritikStok = 2, UyumluModel = "Type-C cihazlar", Watt = 65 },
            new Kulaklik { Ad = "Redmi Buds 6", Marka = "Xiaomi", AlisFiyati = 900, SatisFiyati = 1399, StokAdedi = 8, KritikStok = 2, UyumluModel = "Bluetooth cihazlar", Kablosuz = true },
        ]);
        return urunler;
    }

    // Her modelde MagSafe silikon var; diger iki stil modelden modele doner (cizimler de ayni kurala gore yapildi).
    private static readonly string[] DonenStiller = ["seffaf", "mermer", "karbon", "deri", "cuzdan", "darbe", "simli"];

    public static string[] ModelinKilifStilleri(int modelSirasi) =>
        ["silikon", DonenStiller[2 * modelSirasi % 7], DonenStiller[(2 * modelSirasi + 1) % 7]];

    private static readonly Dictionary<string, (string Ad, string Marka, string Malzeme, decimal Alis, decimal Satis)> KilifStilleri = new()
    {
        ["silikon"] = ("MagSafe Silikon Kılıf", "ESR", "Silikon", 200, 449),
        ["seffaf"] = ("Şeffaf Kılıf", "Spigen", "TPU", 120, 299),
        ["mermer"] = ("Mermer Desenli Kılıf", "Deniz Aksesuar", "Sert PC", 110, 279),
        ["karbon"] = ("Karbon Fiber Kılıf", "Spigen", "TPU", 160, 379),
        ["deri"] = ("Deri Kılıf", "Deniz Aksesuar", "Suni deri", 230, 549),
        ["cuzdan"] = ("Cüzdanlı Kapaklı Kılıf", "Deniz Aksesuar", "Suni deri", 250, 599),
        ["darbe"] = ("Darbe Emici Kılıf", "Ringke", "TPU + PC", 180, 429),
        ["simli"] = ("Simli Kılıf", "Deniz Aksesuar", "TPU", 100, 249),
    };

    // Ornek fiyatlar (TL) demo icindir. Stoklar kritik seviyenin (2) uzerinde tutulur.
    private static readonly (string Model, string Dosya, int DepolamaGb, int RamGb, string Renk, decimal Alis, decimal Satis, int Stok)[] IPhonelar =
    [
        ("iPhone 11", "iphone-11", 64, 4, "Beyaz", 13500, 16999, 4),
        ("iPhone 11 Pro", "iphone-11-pro", 64, 4, "", 15500, 18999, 3),
        ("iPhone 11 Pro Max", "iphone-11-pro-max", 64, 4, "Uzay Grisi", 17000, 20999, 3),
        ("iPhone 12", "iphone-12", 64, 4, "Siyah", 16500, 19999, 5),
        ("iPhone 12 Pro", "iphone-12-pro", 128, 6, "", 19500, 23999, 3),
        ("iPhone 12 Pro Max", "iphone-12-pro-max", 128, 6, "Pasifik Mavisi", 21500, 26499, 3),
        ("iPhone 13", "iphone-13", 128, 4, "Yıldız Işığı", 21000, 25499, 6),
        ("iPhone 13 Pro", "iphone-13-pro", 128, 6, "Sierra Mavisi", 25500, 30999, 3),
        ("iPhone 13 Pro Max", "iphone-13-pro-max", 128, 6, "Altın", 28000, 33999, 3),
        ("iPhone 14", "iphone-14", 128, 6, "Kırmızı", 27000, 32499, 6),
        ("iPhone 14 Pro", "iphone-14-pro", 128, 6, "Uzay Siyahı", 33000, 39999, 4),
        ("iPhone 14 Pro Max", "iphone-14-pro-max", 128, 6, "Koyu Mor", 36500, 43999, 3),
        ("iPhone 15", "iphone-15", 128, 6, "Siyah", 35000, 41999, 7),
        ("iPhone 15 Pro", "iphone-15-pro", 128, 8, "Natürel Titanyum", 43000, 51999, 4),
        ("iPhone 15 Pro Max", "iphone-15-pro-max", 256, 8, "Natürel Titanyum", 50000, 59999, 3),
        ("iPhone 16", "iphone-16", 128, 8, "Lacivert", 44000, 52999, 8),
        ("iPhone 16 Pro", "iphone-16-pro", 128, 8, "Beyaz Titanyum", 55000, 65999, 4),
        ("iPhone 16 Pro Max", "iphone-16-pro-max", 256, 8, "Natürel Titanyum", 63000, 75999, 3),
        ("iPhone 17", "iphone-17", 256, 8, "Sis Mavisi", 56000, 66999, 8),
        ("iPhone 17 Pro", "iphone-17-pro", 256, 12, "Gümüş", 72000, 85999, 5),
        ("iPhone 17 Pro Max", "iphone-17-pro-max", 256, 12, "Kozmik Turuncu", 79000, 94999, 4),
        ("iPhone 18 Pro", "iphone-18-pro", 256, 12, "", 80000, 95999, 5),
        ("iPhone 18 Pro Max", "iphone-18-pro-max", 256, 12, "", 88000, 104999, 4),
    ];
}
