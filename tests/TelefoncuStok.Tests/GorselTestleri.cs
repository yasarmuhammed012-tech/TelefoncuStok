using TelefoncuStok.Data;
using TelefoncuStok.Domain;

namespace TelefoncuStok.Tests;

// [KH-13] Deniz GSM iPhone katalogu ve gorseller
public class GorselTestleri
{
    private static string WebKoku()
    {
        var klasor = new DirectoryInfo(AppContext.BaseDirectory);
        while (klasor is not null && !File.Exists(Path.Combine(klasor.FullName, "TelefoncuStok.slnx")))
            klasor = klasor.Parent;
        Assert.NotNull(klasor);
        return Path.Combine(klasor.FullName, "src", "TelefoncuStok.Web", "wwwroot");
    }

    [Fact]
    public void Deniz_gsm_iphone_11den_18e_her_telefon_icin_uc_farkli_kilif_satar()
    {
        var urunler = VeriTohumlayici.DenizGsmUrunleri();
        var iphonelar = urunler.OfType<Telefon>().Where(t => t.Marka == "Apple").Select(t => t.Ad).ToList();
        Assert.Equal(23, iphonelar.Count);
        Assert.Contains("iPhone 11", iphonelar);
        Assert.Contains("iPhone 18 Pro Max", iphonelar);
        Assert.DoesNotContain("iPhone 18", iphonelar); // duz iPhone 18 henuz cikmadi
        var kiliflar = urunler.OfType<Kilif>().ToList();
        Assert.Equal(iphonelar.SelectMany(m => Enumerable.Repeat(m, 3)), kiliflar.Select(k => k.UyumluModel));
        Assert.All(kiliflar.GroupBy(k => k.UyumluModel), g => Assert.Equal(3, g.Select(k => k.Ad).Distinct().Count()));
        Assert.Equal(8, kiliflar.Select(k => k.Ad).Distinct().Count()); // 8 farkli kilif cesidi
    }

    [Fact]
    public void Her_gorsel_dosyasi_var_ve_her_fotografin_kaynagi_yazili()
    {
        var kok = WebKoku();
        var gorseller = VeriTohumlayici.DenizGsmUrunleri().Select(u => u.Gorsel).OfType<string>().ToList();
        Assert.Equal(92, gorseller.Count);
        Assert.Equal(92, gorseller.Distinct().Count());
        Assert.All(gorseller, g => Assert.True(File.Exists(Path.Combine(kok, g)), $"Eksik görsel: {g}"));

        // Fotograflar (jpg) lisans geregi kaynak listesinde olmali; cizimler (svg) projenin kendisine ait.
        var kaynaklar = GorselKaynaklari.Tumu.Select(k => k.Dosya).ToHashSet();
        Assert.All(gorseller.Where(g => g.EndsWith(".jpg")), g => Assert.Contains(g, kaynaklar));
        Assert.All(GorselKaynaklari.Tumu, k => Assert.False(string.IsNullOrWhiteSpace(k.Yazar)));
    }

    [Fact]
    public void Urun_guncellenince_gorseli_kaybolmaz()
    {
        using var o = new TestOrtami();
        o.DenizYoneticiGirisi();
        var iphone = o.S.Urunler.Listele().OfType<Telefon>().First(t => t.Ad == "iPhone 15");
        var form = new Telefon { Id = iphone.Id, Ad = iphone.Ad, Marka = iphone.Marka, SatisFiyati = 40999, StokAdedi = iphone.StokAdedi, DepolamaGb = 128, RamGb = 6 };
        o.S.Urunler.Guncelle(form);
        var okunan = o.VeritabanindanOku(iphone.Id);
        Assert.Equal((40999m, "gorseller/iphone-15.jpg"), (okunan.SatisFiyati, okunan.Gorsel));
        Assert.Contains(o.S.Urunler.Katalog("iPhone 15 Pro"), u => u.Gorsel == "gorseller/iphone-15-pro.jpg");
    }
}
