using TelefoncuStok.Business;
using TelefoncuStok.Domain;

namespace TelefoncuStok.Tests;

public class UrunServisiTestleri
{
    [Fact]
    public void Giris_yapmadan_urun_listelenemez()
    {
        using var o = new TestOrtami();
        Assert.Throws<YetkisizErisimHatasi>(() => o.S.Urunler.Listele());
    }

    [Fact]
    public void Satici_urun_ekleyemez_silemez_guncelleyemez()
    {
        using var o = new TestOrtami();
        o.SaticiGirisi();
        var ilk = o.S.Urunler.Listele()[0];
        Assert.Throws<YetkisizErisimHatasi>(() => o.S.Urunler.Ekle(new Kilif { Ad = "Yeni", SatisFiyati = 1 }));
        Assert.Throws<YetkisizErisimHatasi>(() => o.S.Urunler.Guncelle(ilk));
        Assert.Throws<YetkisizErisimHatasi>(() => o.S.Urunler.Sil(ilk.Id));
        Assert.Throws<YetkisizErisimHatasi>(() => o.S.Urunler.StokGirisi(ilk.Id, 5));
    }

    [Fact]
    public void Yonetici_urun_ekler_ve_tum_alanlar_veritabaninda_kalir()
    {
        using var o = new TestOrtami(demoVeri: false);
        o.YoneticiGirisi();
        var sarj = new SarjAleti { Ad = "Adaptör", Marka = "Anker", AlisFiyati = 100, SatisFiyati = 200, StokAdedi = 10, KritikStok = 2, UyumluModel = "Type-C", Watt = 65 };
        o.S.Urunler.Ekle(sarj);

        var okunan = Assert.IsType<SarjAleti>(o.VeritabanindanOku(sarj.Id));
        Assert.Equal(("Adaptör", "Type-C", 65, 200m), (okunan.Ad, okunan.UyumluModel, okunan.Watt, okunan.SatisFiyati));
    }

    [Fact]
    public void Zararina_satis_fiyati_reddedilir()
    {
        using var o = new TestOrtami(demoVeri: false);
        o.YoneticiGirisi();
        var hata = Assert.Throws<IsKuraliHatasi>(() =>
            o.S.Urunler.Ekle(new Kilif { Ad = "K", AlisFiyati = 100, SatisFiyati = 90 }));
        Assert.Contains("zararına", hata.Message);
        Assert.Empty(o.S.Urunler.Listele());
    }

    [Fact]
    public void Telefon_icin_depolama_ve_ram_zorunludur()
    {
        using var o = new TestOrtami(demoVeri: false);
        o.YoneticiGirisi();
        Assert.Throws<IsKuraliHatasi>(() => o.S.Urunler.Ekle(new Telefon { Ad = "T", SatisFiyati = 10 }));
    }

    [Fact]
    public void Guncelleme_kaydedilir_ama_kategori_degistirilemez()
    {
        using var o = new TestOrtami(demoVeri: false);
        var t = o.TelefonEkle();
        o.YoneticiGirisi();

        var degisen = (Telefon)o.S.Urunler.Getir(t.Id);
        degisen.SatisFiyati = 1750;
        degisen.Renk = "Kırmızı";
        o.S.Urunler.Guncelle(degisen);
        var okunan = (Telefon)o.VeritabanindanOku(t.Id);
        Assert.Equal((1750m, "Kırmızı"), (okunan.SatisFiyati, okunan.Renk));

        var baskaTur = new Kilif { Id = t.Id, Ad = "K", SatisFiyati = 1 };
        Assert.Throws<IsKuraliHatasi>(() => o.S.Urunler.Guncelle(baskaTur));
    }

    [Fact]
    public void Turkce_harflerde_buyuk_kucuk_harf_farki_gozetilmez()
    {
        using var o = new TestOrtami();
        o.SaticiGirisi();
        var sonuc = o.S.Urunler.Listele("şarj");
        Assert.Equal(2, sonuc.Count);
        Assert.All(sonuc, u => Assert.Equal(Kategoriler.SarjAleti, u.Kategori));
        Assert.Single(o.S.Urunler.Listele("İPHONE", Kategoriler.Kilif)); // uyumlu modelde arar
    }

    [Fact]
    public void Kategori_filtresi_yalnizca_o_kategoriyi_getirir()
    {
        using var o = new TestOrtami();
        o.SaticiGirisi();
        var telefonlar = o.S.Urunler.Listele(kategori: Kategoriler.Telefon);
        Assert.Equal(3, telefonlar.Count);
        Assert.All(telefonlar, u => Assert.IsType<Telefon>(u));
    }

    [Fact]
    public void Stok_girisi_stogu_artirir()
    {
        using var o = new TestOrtami(demoVeri: false);
        var t = o.TelefonEkle(stok: 1);
        o.YoneticiGirisi();
        o.S.Urunler.StokGirisi(t.Id, 9);
        Assert.Equal(10, o.VeritabanindanOku(t.Id).StokAdedi);
    }

    [Fact]
    public void Kritik_stokta_eklenen_urun_icin_olay_tetiklenir()
    {
        using var o = new TestOrtami(demoVeri: false);
        o.YoneticiGirisi();
        var uyarilar = new List<string>();
        o.S.Urunler.KritikStokOlustu += (_, e) => uyarilar.Add(e.Urun.Ad);

        o.TelefonEkle(stok: 10, kritik: 2);
        Assert.Empty(uyarilar);
        o.S.Urunler.Ekle(new Kilif { Ad = "Az kalan", SatisFiyati = 5, StokAdedi = 1, KritikStok = 3 });
        Assert.Equal(new[] { "Az kalan" }, uyarilar);
    }

    [Fact]
    public void Kritik_stok_listesi_en_az_stoktan_baslar()
    {
        using var o = new TestOrtami();
        o.SaticiGirisi();
        var kritik = o.S.Urunler.KritikStoktakiler();
        Assert.Equal(new[] { "Redmi Note 13", "Süper Hızlı Şarj", "Deri Cüzdan Kılıf" }, kritik.Select(u => u.Ad));
    }
}
