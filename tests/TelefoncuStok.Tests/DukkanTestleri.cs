using TelefoncuStok.Business;
using TelefoncuStok.Data;
using TelefoncuStok.Domain;

namespace TelefoncuStok.Tests;

// [KH-12] Pazaryeri: dukkanlar birbirinin verisini goremez ve degistiremez.
public class DukkanTestleri
{
    private static int DenizUrunu(TestOrtami o) =>
        o.Db.Urunler.First(u => u.DukkanId == Dukkan.DenizGsm).Id;

    private static int MerkezUrunu(TestOrtami o) =>
        o.Db.Urunler.First(u => u.DukkanId == Dukkan.Merkez && u.Ad == "iPhone 15").Id;

    [Fact]
    public void Her_dukkanin_calisani_yalnizca_kendi_urunlerini_gorur()
    {
        using var o = new TestOrtami();
        o.DenizYoneticiGirisi();
        Assert.Equal("Deniz GSM", o.S.Oturum.DukkanAdi);
        var deniz = o.S.Urunler.Listele();
        Assert.Equal(96, deniz.Count); // 23 iPhone + 69 kilif + 4 diger urun
        Assert.All(deniz, u => Assert.Equal(Dukkan.DenizGsm, u.DukkanId));
        o.S.Kimlik.CikisYap();

        o.YoneticiGirisi();
        Assert.Equal(9, o.S.Urunler.Listele().Count);
        Assert.Equal("Telefoncu Merkez", o.S.Oturum.DukkanAdi);
    }

    [Fact]
    public void Baska_dukkanin_urunu_okunamaz_degistirilemez_silinemez_satilamaz()
    {
        using var o = new TestOrtami();
        var merkezUrunu = MerkezUrunu(o);
        o.DenizYoneticiGirisi();

        Assert.Throws<YetkisizErisimHatasi>(() => o.S.Urunler.Getir(merkezUrunu));
        Assert.Throws<YetkisizErisimHatasi>(() => o.S.Urunler.StokGirisi(merkezUrunu, 5));
        Assert.Throws<YetkisizErisimHatasi>(() => o.S.Urunler.Sil(merkezUrunu));
        var sahte = new Kilif { Id = merkezUrunu, Ad = "Ele geçirme", SatisFiyati = 1 };
        Assert.Throws<YetkisizErisimHatasi>(() => o.S.Urunler.Guncelle(sahte));
        Assert.Throws<YetkisizErisimHatasi>(() => o.S.Satis.SatisYap(merkezUrunu, 1));

        // Hicbir sey degismedi
        Assert.Equal("iPhone 15", o.VeritabanindanOku(merkezUrunu).Ad);
        Assert.Equal(5, o.VeritabanindanOku(merkezUrunu).StokAdedi);
    }

    [Fact]
    public void Eklenen_urun_her_zaman_ekleyenin_dukkanina_gider()
    {
        using var o = new TestOrtami(demoVeri: false);
        o.DenizYoneticiGirisi();
        var kilif = new Kilif { Ad = "Yeni Kılıf", SatisFiyati = 100, StokAdedi = 5, DukkanId = Dukkan.Merkez };
        o.S.Urunler.Ekle(kilif);
        Assert.Equal(Dukkan.DenizGsm, o.VeritabanindanOku(kilif.Id).DukkanId);
    }

    [Fact]
    public void Raporlar_ve_son_satislar_dukkana_gore_ayridir()
    {
        using var o = new TestOrtami();
        var bugun = o.S.Rapor.Bugun();
        var bas = bugun.AddDays(-13);

        o.YoneticiGirisi();
        Assert.Equal(15, o.S.Rapor.Ozet(bas, bugun).SatisSayisi);
        Assert.All(o.S.Satis.SonSatislar(), s => Assert.Equal(Dukkan.Merkez, s.DukkanId));
        o.S.Kimlik.CikisYap();

        o.DenizYoneticiGirisi();
        var ozet = o.S.Rapor.Ozet(bas, bugun);
        Assert.Equal(9, ozet.SatisSayisi);
        Assert.All(o.S.Rapor.Satislar(bas, bugun), s => Assert.Equal(Dukkan.DenizGsm, s.DukkanId));
        Assert.Equal(1, ozet.KritikUrunSayisi); // Galaxy S24
    }

    [Fact]
    public void Katalog_tum_dukkanlari_dukkan_adiyla_gosterir_ve_dukkana_gore_suzulur()
    {
        using var o = new TestOrtami();
        var katalog = o.S.Urunler.Katalog();
        Assert.Equal(new[] { "Deniz GSM", "Telefoncu Merkez" }, katalog.Select(u => u.DukkanAdi).Distinct().Order());
        Assert.Equal(96, o.S.Urunler.Katalog(dukkanId: Dukkan.DenizGsm).Count);
        Assert.Equal(2, o.S.Urunler.Dukkanlar().Count);
    }

    [Fact]
    public void Iki_dukkandan_alinan_sepet_dukkan_basina_ayri_siparis_olur_ve_her_dukkan_kendininkini_gorur()
    {
        using var o = new TestOrtami();
        var katalog = o.S.Urunler.Katalog();
        var merkez = katalog.First(u => u.DukkanId == Dukkan.Merkez && u.Stok >= 2);
        var deniz = katalog.First(u => u.DukkanId == Dukkan.DenizGsm && u.Stok >= 1);
        var sepet = new Sepet();
        sepet.Ekle(merkez.Id, merkez.Ad, merkez.Fiyat, 2, merkez.Stok, merkez.DukkanAdi);
        sepet.Ekle(deniz.Id, deniz.Ad, deniz.Fiyat, 1, deniz.Stok, deniz.DukkanAdi);

        o.MusteriGirisi();
        var siparisler = o.S.Siparis.SiparisVer(sepet, TestOrtami.Teslimat, TestOrtami.TestKarti);
        Assert.Equal(2, siparisler.Count);
        Assert.Equal(2, o.S.Siparis.Siparislerim().Count);
        var merkezSiparisi = siparisler.Single(s => s.DukkanId == Dukkan.Merkez);
        var denizSiparisi = siparisler.Single(s => s.DukkanId == Dukkan.DenizGsm);
        Assert.Equal(("Telefoncu Merkez", merkez.Fiyat * 2), (merkezSiparisi.DukkanAdi, merkezSiparisi.Toplam));
        Assert.Equal(("Deniz GSM", deniz.Fiyat), (denizSiparisi.DukkanAdi, denizSiparisi.Toplam));
        o.S.Kimlik.CikisYap();

        // Deniz GSM yalnizca kendi siparisini gorur, Merkez'inkini ilerletemez ya da iptal edemez
        o.DenizSaticiGirisi();
        Assert.Equal(denizSiparisi.Id, Assert.Single(o.S.Siparis.TumSiparisler()).Id);
        Assert.Throws<YetkisizErisimHatasi>(() => o.S.Siparis.Ilerlet(merkezSiparisi.Id));
        Assert.Throws<YetkisizErisimHatasi>(() => o.S.Siparis.IptalEt(merkezSiparisi.Id));
        o.S.Siparis.Ilerlet(denizSiparisi.Id);

        // Online satis, urunun dukkaninin raporuna gider
        o.Db.ChangeTracker.Clear();
        Assert.Equal(Dukkan.DenizGsm, o.Db.Satislar.Single(s => s.SiparisId == denizSiparisi.Id).DukkanId);
        Assert.Equal(Dukkan.Merkez, o.Db.Satislar.Single(s => s.SiparisId == merkezSiparisi.Id).DukkanId);
    }

    [Fact]
    public void Eski_veritabanindaki_dukkansiz_calisan_ilk_dukkana_baglanir()
    {
        using var o = new TestOrtami(demoVeri: false);
        var eski = o.Db.Kullanicilar.Single(k => k.Eposta == Demo.Satici);
        eski.DukkanId = null;
        o.Db.SaveChanges();

        Demo.Tohumla(o.Db, o.Saat);

        o.Db.ChangeTracker.Clear();
        Assert.Equal(Dukkan.Merkez, o.Db.Kullanicilar.Single(k => k.Eposta == Demo.Satici).DukkanId);
        Assert.Null(o.Db.Kullanicilar.Single(k => k.Eposta == Demo.Musteri).DukkanId);
        Assert.Equal(VeriTohumlayici.DenizGsmUrunleri().Count, o.Db.Urunler.Count(u => u.DukkanId == Dukkan.DenizGsm));
    }
}
