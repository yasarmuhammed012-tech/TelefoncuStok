using System.Globalization;
using TelefoncuStok.Data;
using TelefoncuStok.Domain;

namespace TelefoncuStok.Business;

// Magaza vitrininde gosterilen urun bilgisi (alis fiyati yok).
public sealed record KatalogUrunu(int Id, string Kategori, string Marka, string Ad, string Detay, decimal Fiyat, int Stok, int DukkanId, string DukkanAdi, string? Gorsel = null)
{
    public bool StoktaVar => Stok > 0;
}

public sealed class KritikStokEventArgs(Urun urun) : EventArgs
{
    public Urun Urun { get; } = urun;
}

// [KH-02] URUN VE STOK IS KURALLARI
// Arayuzler veritabanina dogrudan gitmez; once bu servise gelir. Servis yetkiyi ve kurallari
// kontrol eder, sonra depoya iletir.
public sealed class UrunServisi(UrunDeposu depo, DukkanDeposu dukkanlar, OturumYoneticisi oturum)
{
    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    // [KH-08a] OLAY (event): stok kritik seviyeye dusunce tetiklenir. Masaustu ana formu abone olur.
    // Servis formu tanimaz, yalnizca haber verir (gozlemci / observer deseni).
    public event EventHandler<KritikStokEventArgs>? KritikStokOlustu;

    // [KH-03a] Arama ve kategori filtresi. Turkce harflerde de buyuk/kucuk harf farki gozetilmez
    // ("şarj" yazinca "Şarj" bulunur). Urun sayisi az oldugu icin filtre bellekte yapilir.
    // [KH-12b] Calisan yalnizca kendi dukkaninin urunlerini gorur.
    public List<Urun> Listele(string? arama = null, string? kategori = null) =>
        Filtrele(depo.Dukkanin(oturum.CalisanDukkani()), arama, kategori);

    // [KH-14b] Gelismis filtre (calisan): marka, stok durumu ve fiyat araligi da secilebilir.
    public List<Urun> Listele(UrunFiltresi filtre)
    {
        var liste = Filtrele(depo.Dukkanin(oturum.CalisanDukkani()), filtre.Arama, filtre.Kategori);
        return liste
            .Where(u => string.IsNullOrEmpty(filtre.Marka) || string.Equals(u.Marka, filtre.Marka, StringComparison.CurrentCultureIgnoreCase))
            .Where(u => filtre.Stok switch
            {
                StokDurumu.Stokta => u.StokAdedi > 0,
                StokDurumu.Kritik => u.KritikMi,
                StokDurumu.Tukendi => u.StokAdedi == 0,
                _ => true,
            })
            .Where(u => FiyatAraliginda(u.SatisFiyati, filtre.EnAzFiyat, filtre.EnCokFiyat))
            .ToList();
    }

    // Calisanin dukkanindaki markalar (filtre listesi icin).
    public List<string> Markalar() => MarkaListesi(depo.Dukkanin(oturum.CalisanDukkani()).Select(u => u.Marka));

    // [KH-12a] Pazaryerindeki dukkanlar (vitrinde dukkan filtresi icin).
    public List<Dukkan> Dukkanlar() => dukkanlar.Listele().OrderBy(d => d.Id).ToList();

    // [KH-11c] Herkese acik magaza vitrini: giris gerekmez. Alis fiyati gibi dukkan ici bilgiler
    // disari verilmez; yalnizca vitrinde gereken alanlar (KatalogUrunu) doner.
    // Tum dukkanlarin urunleri; istenirse tek dukkan.
    public List<KatalogUrunu> Katalog(string? arama = null, string? kategori = null, int? dukkanId = null)
    {
        var adlar = dukkanlar.Listele().ToDictionary(d => d.Id, d => d.Ad);
        return Filtrele(depo.Listele().Where(u => dukkanId is null || u.DukkanId == dukkanId).ToList(), arama, kategori)
            .Select(u => new KatalogUrunu(u.Id, u.Kategori, u.Marka, u.Ad, u.DetayBilgisi(), u.SatisFiyati, u.StokAdedi,
                u.DukkanId, adlar.GetValueOrDefault(u.DukkanId, ""), u.Gorsel))
            .ToList();
    }

    // [KH-15a] Vitrin filtresi: marka, fiyat araligi, yalnizca stokta olanlar ve siralama.
    public List<KatalogUrunu> Katalog(KatalogFiltresi filtre)
    {
        var liste = Katalog(filtre.Arama, filtre.Kategori, filtre.DukkanId)
            .Where(u => filtre.Markalar is not { Count: > 0 } || filtre.Markalar.Contains(u.Marka))
            .Where(u => FiyatAraliginda(u.Fiyat, filtre.EnAzFiyat, filtre.EnCokFiyat))
            .Where(u => !filtre.YalnizStokta || u.StoktaVar);
        return (filtre.Siralama switch
        {
            KatalogSiralama.FiyatArtan => liste.OrderBy(u => u.Fiyat),
            KatalogSiralama.FiyatAzalan => liste.OrderByDescending(u => u.Fiyat),
            KatalogSiralama.AdAZ => liste.OrderBy(u => $"{u.Marka} {u.Ad}", StringComparer.Create(Turkce, true)),
            // Onerilen: stokta olanlar once, sonra kategori ve ad sirasi (Filtrele'nin sirasi korunur)
            _ => liste.OrderBy(u => u.StoktaVar ? 0 : 1),
        }).ToList();
    }

    // Vitrindeki markalar.
    public List<string> KatalogMarkalari() => MarkaListesi(depo.Listele().Select(u => u.Marka));

    private static List<string> MarkaListesi(IEnumerable<string> markalar) =>
        markalar.Where(m => m.Length > 0).Distinct().Order(StringComparer.Create(Turkce, true)).ToList();

    private static bool FiyatAraliginda(decimal fiyat, decimal? enAz, decimal? enCok) =>
        (enAz is null || fiyat >= enAz) && (enCok is null || fiyat <= enCok);

    private static List<Urun> Filtrele(List<Urun> urunler, string? arama, string? kategori)
    {
        var metin = arama?.Trim() ?? "";
        return urunler
            .Where(u => kategori is null || u.Kategori == kategori)
            .Where(u => metin.Length == 0
                || Icerir(u.Ad, metin) || Icerir(u.Marka, metin)
                || (u is Aksesuar a && Icerir(a.UyumluModel, metin)))
            .OrderBy(u => Kategoriler.Tumu.ToList().IndexOf(u.Kategori))
            .ThenBy(u => u.Marka, StringComparer.Create(Turkce, true))
            .ThenBy(u => u.Ad, StringComparer.Create(Turkce, true))
            .ToList();
    }

    public Urun Getir(int id)
    {
        oturum.PersonelGerekli();
        var urun = depo.Getir(id) ?? throw new IsKuraliHatasi("Ürün bulunamadı (silinmiş olabilir).");
        oturum.KendiDukkani(urun.DukkanId);
        return urun;
    }

    // [KH-04c] Yeni urun.
    public Urun Ekle(Urun urun)
    {
        oturum.YoneticiGerekli();
        KurallariDenetle(urun);
        urun.DukkanId = oturum.CalisanDukkani(); // urun her zaman ekleyenin dukkanina gider
        depo.Ekle(urun);
        KritikStokDenetle(urun);
        return urun;
    }

    // [KH-05b] Urun guncelleme.
    public void Guncelle(Urun urun)
    {
        oturum.YoneticiGerekli();
        KurallariDenetle(urun);
        var mevcut = depo.Getir(urun.Id) ?? throw new IsKuraliHatasi("Ürün bulunamadı (silinmiş olabilir).");
        oturum.KendiDukkani(mevcut.DukkanId);
        urun.DukkanId = mevcut.DukkanId; // urun baska dukkana tasinamaz
        depo.Guncelle(urun);
        KritikStokDenetle(urun);
    }

    // [KH-06b] Urun silme. Satis kayitlari kalir (UrunId bosalir).
    public void Sil(int id)
    {
        oturum.YoneticiGerekli();
        var urun = depo.Bul(id) ?? throw new IsKuraliHatasi("Ürün bulunamadı (silinmiş olabilir).");
        oturum.KendiDukkani(urun.DukkanId);
        depo.Sil(urun);
    }

    // [KH-10b] Mal kabulu: tedarikciden gelen urunu stoga ekle.
    public void StokGirisi(int id, int adet)
    {
        oturum.YoneticiGerekli();
        var urun = depo.Bul(id) ?? throw new IsKuraliHatasi("Ürün bulunamadı (silinmiş olabilir).");
        oturum.KendiDukkani(urun.DukkanId);
        urun.StokEkle(adet);
        depo.Kaydet();
    }

    // [KH-08c] Kritik seviyedeki urunler, en az stoktan baslayarak.
    public List<Urun> KritikStoktakiler()
    {
        return depo.Dukkanin(oturum.CalisanDukkani()).Where(u => u.KritikMi).OrderBy(u => u.StokAdedi).ThenBy(u => u.Ad).ToList();
    }

    // [KH-08b] Stok kritikse olayi tetikle (ekleme, guncelleme ve satistan sonra cagrilir).
    internal void KritikStokDenetle(Urun urun)
    {
        if (urun.KritikMi)
            KritikStokOlustu?.Invoke(this, new KritikStokEventArgs(urun));
    }

    private static void KurallariDenetle(Urun urun)
    {
        if (urun.SatisFiyati < urun.AlisFiyati)
            throw new IsKuraliHatasi("Satış fiyatı alış fiyatından düşük olamaz (zararına satış).");
        if (urun is Telefon t && (t.DepolamaGb <= 0 || t.RamGb <= 0))
            throw new IsKuraliHatasi("Telefon için depolama ve RAM bilgisi girilmelidir.");
    }

    private static bool Icerir(string kaynak, string aranan) =>
        Turkce.CompareInfo.IndexOf(kaynak, aranan, CompareOptions.IgnoreCase) >= 0;
}
