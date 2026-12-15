using TelefoncuStok.Business;
using TelefoncuStok.Domain;

namespace TelefoncuStok.Tests;

public class SatisTestleri
{
    [Fact]
    public void Satis_stogu_dusurur_ve_kaydi_olusturur()
    {
        using var o = new TestOrtami(demoVeri: false);
        var t = o.TelefonEkle(stok: 5);
        o.SaticiGirisi();

        var satis = o.S.Satis.SatisYap(t.Id, 2);

        Assert.Equal(3, o.VeritabanindanOku(t.Id).StokAdedi);
        Assert.Equal((2, 3000m, 1000m, "Örnek Satıcı"), (satis.Adet, satis.Toplam, satis.Kar, satis.SaticiAdi));
        Assert.Single(o.Db.Satislar);
    }

    [Fact]
    public void Yetersiz_stokta_satis_yapilmaz_ve_hicbir_sey_degismez()
    {
        using var o = new TestOrtami(demoVeri: false);
        var t = o.TelefonEkle(stok: 2);
        o.SaticiGirisi();

        Assert.Throws<IsKuraliHatasi>(() => o.S.Satis.SatisYap(t.Id, 3));
        Assert.Equal(2, o.VeritabanindanOku(t.Id).StokAdedi);
        Assert.Empty(o.Db.Satislar);
    }

    [Fact]
    public void Giris_yapmadan_satis_yapilamaz()
    {
        using var o = new TestOrtami(demoVeri: false);
        var t = o.TelefonEkle();
        Assert.Throws<YetkisizErisimHatasi>(() => o.S.Satis.SatisYap(t.Id, 1));
    }

    [Fact]
    public void Satici_maliyetin_altinda_satamaz_yonetici_satabilir()
    {
        using var o = new TestOrtami(demoVeri: false);
        var t = o.TelefonEkle(alis: 1000, satis: 1500);

        o.SaticiGirisi();
        Assert.Throws<YetkisizErisimHatasi>(() => o.S.Satis.SatisYap(t.Id, 1, 900));
        var indirimli = o.S.Satis.SatisYap(t.Id, 1, 1200); // maliyet ustu indirim serbest
        Assert.Equal(200m, indirimli.Kar);

        o.S.Kimlik.CikisYap();
        o.YoneticiGirisi();
        var zararina = o.S.Satis.SatisYap(t.Id, 1, 900);
        Assert.Equal(-100m, zararina.Kar);
    }

    [Fact]
    public void Satis_sonrasi_stok_kritige_inerse_olay_tetiklenir()
    {
        using var o = new TestOrtami(demoVeri: false);
        var t = o.TelefonEkle(stok: 4, kritik: 2);
        o.SaticiGirisi();
        var uyarilar = 0;
        o.S.Urunler.KritikStokOlustu += (_, _) => uyarilar++;

        o.S.Satis.SatisYap(t.Id, 1); // 3 kaldi
        Assert.Equal(0, uyarilar);
        o.S.Satis.SatisYap(t.Id, 1); // 2 kaldi = kritik
        Assert.Equal(1, uyarilar);
    }

    [Fact]
    public void Urun_silinse_de_satis_kaydi_kalir()
    {
        using var o = new TestOrtami(demoVeri: false);
        var t = o.TelefonEkle();
        o.YoneticiGirisi();
        o.S.Satis.SatisYap(t.Id, 1);
        o.S.Urunler.Sil(t.Id);

        o.Db.ChangeTracker.Clear();
        var satis = Assert.Single(o.Db.Satislar);
        Assert.Null(satis.UrunId);
        Assert.Contains("Test Telefon", satis.UrunAdi);
    }

    [Fact]
    public void Son_satislar_yeniden_eskiye_siralanir()
    {
        using var o = new TestOrtami(demoVeri: false);
        var t = o.TelefonEkle(stok: 10);
        o.SaticiGirisi();
        o.S.Satis.SatisYap(t.Id, 1);
        o.Saat.Simdi = o.Saat.Simdi.AddMinutes(5);
        o.S.Satis.SatisYap(t.Id, 3);

        Assert.Equal(new[] { 3, 1 }, o.S.Satis.SonSatislar().Select(s => s.Adet));
    }
}
