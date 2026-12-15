using TelefoncuStok.Domain;

namespace TelefoncuStok.Tests;

// Domain siniflarinin kendi kurallari (kapsulleme, kalitim, cok bicimlilik, fabrika).
public class UrunModelTestleri
{
    [Fact]
    public void Bos_ad_kabul_edilmez()
    {
        var t = new Telefon();
        Assert.Throws<IsKuraliHatasi>(() => t.Ad = "   ");
    }

    [Theory]
    [InlineData(-1, 0, 0)]
    [InlineData(0, -1, 0)]
    [InlineData(0, 0, -1)]
    public void Negatif_fiyat_ve_stok_kabul_edilmez(decimal alis, decimal satis, int stok)
    {
        var k = new Kilif();
        Assert.Throws<IsKuraliHatasi>(() =>
        {
            k.AlisFiyati = alis;
            k.SatisFiyati = satis;
            k.StokAdedi = stok;
        });
    }

    [Fact]
    public void Stok_dusur_yetersiz_stokta_hata_verir_ve_stogu_degistirmez()
    {
        var t = new Telefon { Ad = "A", StokAdedi = 2 };
        var hata = Assert.Throws<IsKuraliHatasi>(() => t.StokDusur(3));
        Assert.Contains("Yetersiz stok", hata.Message);
        Assert.Equal(2, t.StokAdedi);
    }

    [Fact]
    public void Stok_dusur_ve_ekle_dogru_calisir()
    {
        var t = new Telefon { Ad = "A", StokAdedi = 5 };
        t.StokDusur(2);
        t.StokEkle(10);
        Assert.Equal(13, t.StokAdedi);
        Assert.Throws<IsKuraliHatasi>(() => t.StokDusur(0));
        Assert.Throws<IsKuraliHatasi>(() => t.StokEkle(-1));
    }

    [Fact]
    public void Kritik_seviye_esit_ya_da_altindaysa_kritiktir()
    {
        var t = new Telefon { Ad = "A", StokAdedi = 3, KritikStok = 3 };
        Assert.True(t.KritikMi);
        t.StokAdedi = 4;
        Assert.False(t.KritikMi);
    }

    [Fact]
    public void Detay_bilgisi_her_turde_farkli_uretilir()
    {
        Urun[] urunler =
        [
            new Telefon { Ad = "X", Marka = "M", DepolamaGb = 128, RamGb = 8, Renk = "Mavi" },
            new Kilif { Ad = "K", Marka = "M", UyumluModel = "X", Malzeme = "Deri" },
            new SarjAleti { Ad = "S", Marka = "M", Watt = 20 },
            new Kulaklik { Ad = "B", Marka = "M", Kablosuz = true },
        ];
        Assert.Equal("M X - 128 GB / 8 GB RAM Mavi", urunler[0].DetayBilgisi());
        Assert.Equal("M K (X uyumlu) - Deri", urunler[1].DetayBilgisi());
        Assert.Equal("M S - 20W", urunler[2].DetayBilgisi());
        Assert.Equal("M B - Kablosuz", urunler[3].DetayBilgisi());
    }

    [Fact]
    public void Fabrika_her_kategori_icin_dogru_sinifi_uretir()
    {
        foreach (var k in Kategoriler.Tumu)
            Assert.Equal(k, UrunFabrikasi.Olustur(k).Kategori);
        Assert.IsType<SarjAleti>(UrunFabrikasi.Olustur(Kategoriler.SarjAleti));
        Assert.Throws<IsKuraliHatasi>(() => UrunFabrikasi.Olustur("Tablet"));
    }
}
