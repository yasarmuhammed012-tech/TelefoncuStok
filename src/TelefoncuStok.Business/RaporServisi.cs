using TelefoncuStok.Data;
using TelefoncuStok.Domain;

namespace TelefoncuStok.Business;

public sealed record RaporOzeti(
    int SatisSayisi,
    int SatilanAdet,
    decimal Ciro,
    decimal Kar,
    decimal StokDegeri,
    int KritikUrunSayisi);

public sealed record SatisGrubu(string Ad, int Adet, decimal Ciro, decimal Kar);

public sealed record GunlukCiro(DateOnly Gun, decimal Ciro);

// [KH-09c] RAPORLAR (yalnizca yonetici). Tarihler yerel gun olarak secilir, veritabaninda UTC tutulur.
// SQLite decimal toplamayi desteklemedigi icin toplamlar bellekte (LINQ) yapilir.
public sealed class RaporServisi(UrunDeposu urunler, SatisDeposu satislar, UrunServisi urunServisi, OturumYoneticisi oturum, TimeProvider saat)
{
    public List<Satis> Satislar(DateOnly bas, DateOnly bit)
    {
        oturum.YoneticiGerekli();
        if (bas > bit)
            throw new IsKuraliHatasi("Başlangıç tarihi bitişten sonra olamaz.");
        // [KH-12c] Yonetici yalnizca kendi dukkaninin satislarini gorur.
        return satislar.Araliktakiler(UtcBaslangic(bas), UtcBaslangic(bit.AddDays(1)), oturum.CalisanDukkani());
    }

    public RaporOzeti Ozet(DateOnly bas, DateOnly bit)
    {
        var liste = Satislar(bas, bit);
        var stok = urunler.Dukkanin(oturum.CalisanDukkani());
        return new RaporOzeti(
            liste.Count,
            liste.Sum(s => s.Adet),
            liste.Sum(s => s.Toplam),
            liste.Sum(s => s.Kar),
            stok.Sum(u => u.StokDegeri),
            stok.Count(u => u.KritikMi));
    }

    public List<SatisGrubu> EnCokSatanlar(DateOnly bas, DateOnly bit, int adet = 10) =>
        Grupla(Satislar(bas, bit), s => s.UrunAdi).OrderByDescending(g => g.Adet).ThenByDescending(g => g.Ciro).Take(adet).ToList();

    public List<SatisGrubu> KategoriBazli(DateOnly bas, DateOnly bit) =>
        Grupla(Satislar(bas, bit), s => s.Kategori).OrderByDescending(g => g.Ciro).ToList();

    // Secilen araliktaki her gun icin ciro (satis olmayan gunler 0).
    public List<GunlukCiro> Gunluk(DateOnly bas, DateOnly bit)
    {
        var liste = Satislar(bas, bit);
        var gunler = new List<GunlukCiro>();
        for (var g = bas; g <= bit; g = g.AddDays(1))
            gunler.Add(new GunlukCiro(g, liste.Where(s => YerelGun(s.Tarih) == g).Sum(s => s.Toplam)));
        return gunler;
    }

    // [KH-16d] Vitrindeki "Cok satanlar" seridi: son 30 gunde tum dukkanlarda en cok satilan, stokta olan urunler.
    // Herkese aciktir ama satis adedi disari verilmez; yalnizca siralama kullanilir.
    public List<KatalogUrunu> VitrinCokSatanlar(int adet = 12, int gun = 30)
    {
        var bit = Bugun();
        var adetler = satislar.UrunAdetleri(UtcBaslangic(bit.AddDays(-(gun - 1))), UtcBaslangic(bit.AddDays(1)));
        return urunServisi.Katalog()
            .Where(u => u.StoktaVar && adetler.ContainsKey(u.Id))
            .OrderByDescending(u => adetler[u.Id]).ThenBy(u => u.Fiyat)
            .Take(adet)
            .ToList();
    }

    // [KH-14c] Urun karliligi ve satis performansi. Yonetici ve satici gorebilir (yalnizca kendi dukkani).
    // Son "gun" gunde her urunden kac adet satildi, ne kadar ciro ve kar getirdi; kar yuzdesi urunden gelir.
    public List<UrunPerformansi> UrunPerformanslari(UrunFiltresi filtre, int gun = 30)
    {
        oturum.PersonelGerekli();
        if (gun < 1)
            throw new IsKuraliHatasi("Gün sayısı en az 1 olmalı.");
        var bit = Bugun();
        var bas = bit.AddDays(-(gun - 1));
        var satisToplamlari = satislar
            .Araliktakiler(UtcBaslangic(bas), UtcBaslangic(bit.AddDays(1)), oturum.CalisanDukkani())
            .Where(s => s.UrunId is not null)
            .GroupBy(s => s.UrunId!.Value)
            .ToDictionary(g => g.Key, g => (Adet: g.Sum(s => s.Adet), Ciro: g.Sum(s => s.Toplam), Kar: g.Sum(s => s.Kar)));

        var liste = urunServisi.Listele(filtre).Select(u => satisToplamlari.TryGetValue(u.Id, out var t)
            ? new UrunPerformansi(u, t.Adet, t.Ciro, t.Kar)
            : new UrunPerformansi(u, 0, 0, 0));

        return (filtre.Siralama switch
        {
            UrunSiralama.EnCokSatan => liste.OrderByDescending(p => p.SatilanAdet).ThenByDescending(p => p.Ciro),
            UrunSiralama.KarYuzdesiYuksek => liste.OrderByDescending(p => p.KarYuzdesi),
            UrunSiralama.KarYuzdesiDusuk => liste.OrderBy(p => p.KarYuzdesi),
            UrunSiralama.FiyatArtan => liste.OrderBy(p => p.Urun.SatisFiyati),
            UrunSiralama.FiyatAzalan => liste.OrderByDescending(p => p.Urun.SatisFiyati),
            UrunSiralama.StokAz => liste.OrderBy(p => p.Urun.StokAdedi),
            _ => liste,
        }).ToList();
    }

    public DateOnly Bugun() => DateOnly.FromDateTime(saat.GetLocalNow().DateTime);

    private DateOnly YerelGun(DateTime utc) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(utc, saat.LocalTimeZone));

    private DateTime UtcBaslangic(DateOnly gun) =>
        TimeZoneInfo.ConvertTimeToUtc(gun.ToDateTime(TimeOnly.MinValue), saat.LocalTimeZone);

    private static IEnumerable<SatisGrubu> Grupla(List<Satis> liste, Func<Satis, string> anahtar) =>
        liste.GroupBy(anahtar).Select(g => new SatisGrubu(g.Key, g.Sum(s => s.Adet), g.Sum(s => s.Toplam), g.Sum(s => s.Kar)));
}
