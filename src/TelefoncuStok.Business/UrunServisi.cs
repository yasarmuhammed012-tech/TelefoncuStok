using System.Globalization;
using TelefoncuStok.Data;
using TelefoncuStok.Domain;

namespace TelefoncuStok.Business;

// Magaza vitrininde gosterilen urun bilgisi (alis fiyati yok).
public sealed record KatalogUrunu(int Id, string Kategori, string Marka, string Ad, string Detay, decimal Fiyat, int Stok)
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
public sealed class UrunServisi(UrunDeposu depo, OturumYoneticisi oturum)
{
    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    // [KH-08a] OLAY (event): stok kritik seviyeye dusunce tetiklenir. Masaustu ana formu abone olur.
    // Servis formu tanimaz, yalnizca haber verir (gozlemci / observer deseni).
    public event EventHandler<KritikStokEventArgs>? KritikStokOlustu;

    // [KH-03a] Arama ve kategori filtresi. Turkce harflerde de buyuk/kucuk harf farki gozetilmez
    // ("şarj" yazinca "Şarj" bulunur). Urun sayisi az oldugu icin filtre bellekte yapilir.
    public List<Urun> Listele(string? arama = null, string? kategori = null)
    {
        oturum.PersonelGerekli();
        return Filtrele(depo.Listele(), arama, kategori);
    }

    // [KH-11c] Herkese acik magaza vitrini: giris gerekmez. Alis fiyati gibi dukkan ici bilgiler
    // disari verilmez; yalnizca vitrinde gereken alanlar (KatalogUrunu) doner.
    public List<KatalogUrunu> Katalog(string? arama = null, string? kategori = null) =>
        Filtrele(depo.Listele(), arama, kategori)
            .Select(u => new KatalogUrunu(u.Id, u.Kategori, u.Marka, u.Ad, u.DetayBilgisi(), u.SatisFiyati, u.StokAdedi))
            .ToList();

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
        return depo.Getir(id) ?? throw new IsKuraliHatasi("Ürün bulunamadı (silinmiş olabilir).");
    }

    // [KH-04c] Yeni urun.
    public Urun Ekle(Urun urun)
    {
        oturum.YoneticiGerekli();
        KurallariDenetle(urun);
        depo.Ekle(urun);
        KritikStokDenetle(urun);
        return urun;
    }

    // [KH-05b] Urun guncelleme.
    public void Guncelle(Urun urun)
    {
        oturum.YoneticiGerekli();
        KurallariDenetle(urun);
        depo.Guncelle(urun);
        KritikStokDenetle(urun);
    }

    // [KH-06b] Urun silme. Satis kayitlari kalir (UrunId bosalir).
    public void Sil(int id)
    {
        oturum.YoneticiGerekli();
        var urun = depo.Bul(id) ?? throw new IsKuraliHatasi("Ürün bulunamadı (silinmiş olabilir).");
        depo.Sil(urun);
    }

    // [KH-10b] Mal kabulu: tedarikciden gelen urunu stoga ekle.
    public void StokGirisi(int id, int adet)
    {
        oturum.YoneticiGerekli();
        var urun = depo.Bul(id) ?? throw new IsKuraliHatasi("Ürün bulunamadı (silinmiş olabilir).");
        urun.StokEkle(adet);
        depo.Kaydet();
    }

    // [KH-08c] Kritik seviyedeki urunler, en az stoktan baslayarak.
    public List<Urun> KritikStoktakiler()
    {
        oturum.PersonelGerekli();
        return depo.Listele().Where(u => u.KritikMi).OrderBy(u => u.StokAdedi).ThenBy(u => u.Ad).ToList();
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
