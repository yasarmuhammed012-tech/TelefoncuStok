using TelefoncuStok.Business;
using TelefoncuStok.Domain;

namespace TelefoncuStok.Tests;

// [KH-14] Calisan filtreleri ve urun karliligi, [KH-15] musteri vitrini filtreleri
public class FiltreVeKarlilikTestleri
{
    [Theory]
    [InlineData(80, 100, 20.0)]     // alis 80, satis 100 -> satis fiyatinin %20'si kar
    [InlineData(150, 349, 57.0)]
    [InlineData(0, 0, 0)]           // satis fiyati 0 ise bolme yapilmaz
    public void Kar_yuzdesi_satis_fiyati_uzerinden_hesaplanir(double alis, double satis, double beklenen)
    {
        var kilif = new Kilif { Ad = "K", AlisFiyati = (decimal)alis, SatisFiyati = (decimal)satis };
        Assert.Equal((decimal)beklenen, kilif.KarYuzdesi);
    }

    [Fact]
    public void Satici_gelis_fiyatini_kar_yuzdesini_ve_en_cok_satanlari_gorur()
    {
        using var o = new TestOrtami();
        o.SaticiGirisi();

        var liste = o.S.Rapor.UrunPerformanslari(new UrunFiltresi(Siralama: UrunSiralama.EnCokSatan));

        Assert.Equal(9, liste.Count);
        Assert.All(liste, p => Assert.Equal(Dukkan.Merkez, p.Urun.DukkanId));
        Assert.Equal(("Şeffaf Kılıf", 6), (liste[0].Urun.Ad, liste[0].SatilanAdet)); // 2 + 1 + 3 adet
        Assert.Equal(20, liste.Sum(p => p.SatilanAdet));
        Assert.Equal(150m, liste[0].Urun.AlisFiyati);
        Assert.Equal(57.0m, liste[0].KarYuzdesi);
        Assert.Equal(liste[0].Urun.BirimKar * 6, liste[0].Kar);
    }

    [Fact]
    public void Kar_yuzdesine_gore_siralanir()
    {
        using var o = new TestOrtami();
        o.SaticiGirisi();

        var yuksek = o.S.Rapor.UrunPerformanslari(new UrunFiltresi(Siralama: UrunSiralama.KarYuzdesiYuksek));
        var dusuk = o.S.Rapor.UrunPerformanslari(new UrunFiltresi(Siralama: UrunSiralama.KarYuzdesiDusuk));

        Assert.Equal("Deri Cüzdan Kılıf", yuksek[0].Urun.Ad);
        Assert.Equal("iPhone 15", dusuk[0].Urun.Ad);
        Assert.True(yuksek.Zip(yuksek.Skip(1)).All(c => c.First.KarYuzdesi >= c.Second.KarYuzdesi));
    }

    [Fact]
    public void Calisan_stok_durumu_marka_ve_fiyat_araligina_gore_filtreler()
    {
        using var o = new TestOrtami();
        o.SaticiGirisi();

        Assert.Equal(new[] { "Deri Cüzdan Kılıf", "Redmi Note 13", "Süper Hızlı Şarj" },
            o.S.Urunler.Listele(new UrunFiltresi(Stok: StokDurumu.Kritik)).Select(u => u.Ad).Order());
        Assert.Empty(o.S.Urunler.Listele(new UrunFiltresi(Stok: StokDurumu.Tukendi)));
        Assert.Equal(3, o.S.Urunler.Listele(new UrunFiltresi(Marka: "samsung")).Count); // buyuk/kucuk harf fark etmez
        Assert.All(o.S.Urunler.Listele(new UrunFiltresi(EnAzFiyat: 10000)), u => Assert.True(u.SatisFiyati >= 10000));
        Assert.Equal(3, o.S.Urunler.Listele(new UrunFiltresi(EnAzFiyat: 10000)).Count);
        Assert.Single(o.S.Urunler.Listele(new UrunFiltresi(Kategori: Kategoriler.Telefon, EnAzFiyat: 40000, EnCokFiyat: 50000)));
        Assert.Contains("Samsung", o.S.Urunler.Markalar());
    }

    [Fact]
    public void Her_dukkan_yalnizca_kendi_urun_performansini_gorur_musteri_hic_goremez()
    {
        using var o = new TestOrtami();
        o.DenizSaticiGirisi();
        var deniz = o.S.Rapor.UrunPerformanslari(new UrunFiltresi());
        Assert.Equal(96, deniz.Count);
        Assert.All(deniz, p => Assert.Equal(Dukkan.DenizGsm, p.Urun.DukkanId));
        Assert.Equal(12, deniz.Sum(p => p.SatilanAdet));
        o.S.Kimlik.CikisYap();

        o.MusteriGirisi();
        Assert.Throws<YetkisizErisimHatasi>(() => o.S.Rapor.UrunPerformanslari(new UrunFiltresi()));
        o.S.Kimlik.CikisYap();
        Assert.Throws<YetkisizErisimHatasi>(() => o.S.Rapor.UrunPerformanslari(new UrunFiltresi()));
    }

    [Fact]
    public void Satis_yapilinca_performans_listesi_guncellenir()
    {
        using var o = new TestOrtami();
        o.SaticiGirisi();
        var once = o.S.Rapor.UrunPerformanslari(new UrunFiltresi("EarPods")).Single();
        o.S.Satis.SatisYap(once.Urun.Id, 3);
        var sonra = o.S.Rapor.UrunPerformanslari(new UrunFiltresi("EarPods")).Single();
        Assert.Equal(once.SatilanAdet + 3, sonra.SatilanAdet);
        Assert.Equal(once.Kar + 3 * once.Urun.BirimKar, sonra.Kar);
    }

    [Fact]
    public void Vitrin_marka_fiyat_ve_siralama_filtresi()
    {
        using var o = new TestOrtami();
        var liste = o.S.Urunler.Katalog(new KatalogFiltresi(Markalar: ["Apple"], EnAzFiyat: 50000, Siralama: KatalogSiralama.FiyatAzalan));

        Assert.NotEmpty(liste);
        Assert.All(liste, u => Assert.Equal("Apple", u.Marka));
        Assert.All(liste, u => Assert.True(u.Fiyat >= 50000));
        Assert.Equal("iPhone 18 Pro Max", liste[0].Ad);
        Assert.Equal(liste.OrderByDescending(u => u.Fiyat).Select(u => u.Id), liste.Select(u => u.Id));
        Assert.Contains("Xiaomi", o.S.Urunler.KatalogMarkalari());
    }

    [Fact]
    public void Vitrinde_tukenen_urun_istenirse_gizlenir_onerilen_siralamada_sona_kalir()
    {
        using var o = new TestOrtami();
        var tukenen = o.TelefonEkle(stok: 0);

        var hepsi = o.S.Urunler.Katalog(new KatalogFiltresi());
        var stoktakiler = o.S.Urunler.Katalog(new KatalogFiltresi(YalnizStokta: true));

        Assert.Equal(tukenen.Id, hepsi[^1].Id);
        Assert.DoesNotContain(stoktakiler, u => u.Id == tukenen.Id);
        Assert.Equal(hepsi.Count - 1, stoktakiler.Count);
    }
}
