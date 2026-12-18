using TelefoncuStok.Business;
using TelefoncuStok.Domain;

namespace TelefoncuStok.Tests;

// [KH-16] Magaza: urun detayi, uyumlu urunler, ozellik tablosu (cok bicimlilik), favoriler, cok satanlar
public class MagazaTestleri
{
    [Fact]
    public void Her_urun_turu_kendi_ozellik_satirlarini_ekler()
    {
        Urun[] urunler =
        [
            new Telefon { Ad = "iPhone 15", Marka = "Apple", DepolamaGb = 128, RamGb = 6, Renk = "Siyah" },
            new Kilif { Ad = "Deri Kılıf", Marka = "X", UyumluModel = "iPhone 15", Malzeme = "Suni deri" },
            new SarjAleti { Ad = "GaN", Marka = "Y", Watt = 65 },
            new Kulaklik { Ad = "Buds", Marka = "Z", Kablosuz = true },
        ];
        var ozellikler = urunler.Select(u => u.Ozellikler().ToDictionary(o => o.Ad, o => o.Deger)).ToArray();

        Assert.Equal("128 GB", ozellikler[0]["Dahili hafıza"]);
        Assert.Equal("6 GB", ozellikler[0]["RAM"]);
        Assert.Equal("iPhone 15", ozellikler[1]["Uyumlu model"]);   // Aksesuar'dan (ara sinif)
        Assert.Equal("Suni deri", ozellikler[1]["Malzeme"]);         // Kilif'in kendisinden
        Assert.Equal("65 W", ozellikler[2]["Güç"]);
        Assert.Equal("Kablosuz (Bluetooth)", ozellikler[3]["Bağlantı"]);
        Assert.All(ozellikler, o => Assert.True(o.ContainsKey("Marka") && o.ContainsKey("Kategori"))); // temel siniftan
    }

    [Fact]
    public void Telefon_detayinda_o_modelin_kiliflari_once_listelenir()
    {
        using var o = new TestOrtami();
        var iphone = o.S.Urunler.Katalog("iPhone 15 Pro Max", Kategoriler.Telefon).Single();

        var detay = o.S.Urunler.Detay(iphone.Id);

        Assert.Equal(iphone.Id, detay.Urun.Id);
        Assert.Equal("iPhone 15 Pro Max için uyumlu aksesuarlar", detay.UyumluBaslik);
        Assert.Equal(3, detay.Uyumlular.Count(u => u.Kategori == Kategoriler.Kilif));
        Assert.All(detay.Uyumlular, u => Assert.Contains("iPhone 15 Pro Max", u.Detay));
        Assert.Contains(detay.Ozellikler, x => x.Ad == "Dahili hafıza");
        Assert.All(detay.AyniDukkandan, u => Assert.Equal(iphone.DukkanId, u.DukkanId));
        Assert.DoesNotContain(detay.AyniDukkandan, u => u.Id == iphone.Id);
    }

    [Fact]
    public void Kilif_detayinda_uyumlu_telefon_ilk_sirada_gelir()
    {
        using var o = new TestOrtami();
        var kilif = o.S.Urunler.Katalog("iPhone 13", Kategoriler.Kilif).First(u => u.Detay.Contains("(iPhone 13 uyumlu)"));

        var detay = o.S.Urunler.Detay(kilif.Id);

        Assert.Equal(Kategoriler.Telefon, detay.Uyumlular[0].Kategori);
        Assert.Equal("iPhone 13", detay.Uyumlular[0].Ad);
        Assert.Equal(2, detay.Uyumlular.Count(u => u.Kategori == Kategoriler.Kilif)); // ayni modelin diger 2 kilifi
        Assert.DoesNotContain(detay.Uyumlular, u => u.Id == kilif.Id);
    }

    [Fact]
    public void Olmayan_urunun_detayi_istenince_anlasilir_hata_verir()
    {
        using var o = new TestOrtami();
        var hata = Assert.Throws<IsKuraliHatasi>(() => o.S.Urunler.Detay(999_999));
        Assert.Contains("bulunamadı", hata.Message);
    }

    [Fact]
    public void Favori_dugmesi_ekler_ve_ikinci_basista_cikarir()
    {
        var f = new Favoriler();
        Assert.True(f.Degistir(5));
        Assert.True(f.Degistir(8));
        Assert.Equal([8, 5], f.Urunler);  // en son begenilen en ustte
        Assert.False(f.Degistir(5));       // ikinci basis: cikarir
        Assert.Equal(1, f.Sayi);
        Assert.True(f.Iceriyor(8));
        Assert.False(f.Iceriyor(5));
    }

    [Fact]
    public void Vitrindeki_cok_satanlar_satis_adedine_gore_siralanir_ve_giris_gerektirmez()
    {
        using var o = new TestOrtami(); // kimse giris yapmadi

        var cokSatanlar = o.S.Rapor.VitrinCokSatanlar(5);

        Assert.Equal(5, cokSatanlar.Count);
        Assert.Equal("Şeffaf Kılıf", cokSatanlar[0].Ad); // Telefoncu Merkez, son 30 gunde 6 adet
        Assert.All(cokSatanlar, u => Assert.True(u.StoktaVar));
    }
}
