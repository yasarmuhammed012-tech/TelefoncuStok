using TelefoncuStok.Business;
using TelefoncuStok.Domain;

namespace TelefoncuStok.Tests;

public class SepetTestleri
{
    [Fact]
    public void Ayni_urun_tekrar_eklenince_adedi_artar_ve_toplam_dogrudur()
    {
        var sepet = new Sepet();
        sepet.Ekle(1, "Kılıf", 100, 1, 10);
        sepet.Ekle(1, "Kılıf", 100, 2, 10);
        sepet.Ekle(2, "Şarj", 250, 1, 10);

        Assert.Equal(2, sepet.Kalemler.Count);
        Assert.Equal(4, sepet.UrunSayisi);
        Assert.Equal(550m, sepet.Toplam);
    }

    [Fact]
    public void Sepetteki_adet_stogu_gecemez()
    {
        var sepet = new Sepet();
        sepet.Ekle(1, "Telefon", 1000, 2, 3);
        Assert.Throws<IsKuraliHatasi>(() => sepet.Ekle(1, "Telefon", 1000, 2, 3));
        Assert.Equal(2, sepet.UrunSayisi);
    }

    [Fact]
    public void Adet_sifira_inince_urun_sepetten_cikar()
    {
        var sepet = new Sepet();
        sepet.Ekle(1, "Kılıf", 100, 2, 10);
        sepet.AdetDegistir(1, 0);
        Assert.True(sepet.BosMu);
    }
}

public class DemoOdemeTestleri
{
    private static readonly DateTime Simdi = new(2026, 12, 14, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Test_karti_onaylanir_ve_yalnizca_son_dort_hane_kalir()
    {
        var bilgi = DemoOdeme.Onayla(new KartBilgisi("A B", "4242 4242 4242 4242", 12, 2030, "123"), Simdi);
        Assert.Equal("Kart •••• 4242 (demo)", bilgi);
    }

    [Theory]
    [InlineData("4242 4242 4242 4241", 12, 2030, "123")] // Luhn hatali
    [InlineData("4242 4242 4242 4242", 11, 2026, "123")] // suresi gecmis
    [InlineData("4242 4242 4242 4242", 12, 2030, "12")]  // CVC kisa
    [InlineData("4000 0000 0000 0002", 12, 2030, "123")] // reddedilen test karti
    public void Gecersiz_ya_da_reddedilen_kart_hata_verir(string numara, int ay, int yil, string cvc)
    {
        Assert.Throws<IsKuraliHatasi>(() => DemoOdeme.Onayla(new KartBilgisi("A B", numara, ay, yil, cvc), Simdi));
    }
}

public class KayitTestleri
{
    [Fact]
    public void Kayit_olan_kisi_musteri_olarak_oturum_acar()
    {
        using var o = new TestOrtami(demoVeri: false);
        o.S.KayitOl("Ayşe Yılmaz", "  Ayse@Ornek.test ", "Parola123", "Parola123");

        Assert.True(o.S.Oturum.Acik);
        Assert.Equal(Rol.Musteri, o.S.Oturum.Rol);
        o.S.Kimlik.CikisYap();
        o.S.Kimlik.GirisYap("ayse@ornek.test", "Parola123");
        Assert.Equal("Ayşe Yılmaz", o.S.Oturum.AdSoyad);
    }

    [Theory]
    [InlineData("Ay", "a@ornek.test", "Parola123", "Parola123")]          // ad kisa
    [InlineData("Ayşe Yılmaz", "gecersiz", "Parola123", "Parola123")]     // e-posta
    [InlineData("Ayşe Yılmaz", "a@ornek.test", "kisa1", "kisa1")]         // parola kisa
    [InlineData("Ayşe Yılmaz", "a@ornek.test", "sadeceharf", "sadeceharf")] // rakam yok
    [InlineData("Ayşe Yılmaz", "a@ornek.test", "Parola123", "Parola124")] // eslesmiyor
    [InlineData("Ayşe Yılmaz", "musteri@ornek.test", "Parola123", "Parola123")] // e-posta kayitli
    public void Hatali_kayit_reddedilir(string ad, string eposta, string parola, string tekrar)
    {
        using var o = new TestOrtami(demoVeri: false);
        Assert.Throws<IsKuraliHatasi>(() => o.S.KayitOl(ad, eposta, parola, tekrar));
        Assert.False(o.S.Oturum.Acik);
    }
}

public class SiparisTestleri
{
    private static Sepet SepetOlustur(Urun urun, int adet)
    {
        var sepet = new Sepet();
        sepet.Ekle(urun.Id, urun.Ad, urun.SatisFiyati, adet, urun.StokAdedi);
        return sepet;
    }

    [Fact]
    public void Katalog_giris_gerektirmez_ve_alis_fiyatini_vermez()
    {
        using var o = new TestOrtami();
        var katalog = o.S.Urunler.Katalog();
        Assert.Equal(105, katalog.Count); // Telefoncu Merkez 9 + Deniz GSM 96
        Assert.DoesNotContain(typeof(KatalogUrunu).GetProperties(), p => p.Name.Contains("Alis"));
    }

    [Fact]
    public void Musteri_dukkan_ekranlarini_kullanamaz()
    {
        using var o = new TestOrtami();
        o.MusteriGirisi();
        Assert.Throws<YetkisizErisimHatasi>(() => o.S.Urunler.Listele());
        Assert.Throws<YetkisizErisimHatasi>(() => o.S.Satis.SatisYap(1, 1));
        Assert.Throws<YetkisizErisimHatasi>(() => o.S.Siparis.TumSiparisler());
    }

    [Fact]
    public void Siparis_stogu_duser_satis_kaydi_olusturur_ve_sepeti_bosaltir()
    {
        using var o = new TestOrtami(demoVeri: false);
        var t = o.TelefonEkle(stok: 5, kritik: 1);
        o.MusteriGirisi();
        var sepet = SepetOlustur(t, 2);

        var siparis = o.S.Siparis.SiparisVer(sepet, TestOrtami.Teslimat, TestOrtami.TestKarti).Single();

        Assert.True(sepet.BosMu);
        Assert.Equal(3, o.VeritabanindanOku(t.Id).StokAdedi);
        Assert.Equal((SiparisDurumu.Alindi, 3000m, "05551234567", "Kart •••• 4242 (demo)"),
            (siparis.Durum, siparis.Toplam, siparis.Telefon, siparis.OdemeBilgisi));
        var satis = Assert.Single(o.Db.Satislar);
        Assert.Equal((siparis.Id, 2, "Online: Örnek Müşteri"), (satis.SiparisId, satis.Adet, satis.SaticiAdi));
        Assert.Single(o.S.Siparis.Siparislerim());
    }

    [Fact]
    public void Yetersiz_stokta_ya_da_reddedilen_kartta_hicbir_sey_yazilmaz()
    {
        using var o = new TestOrtami(demoVeri: false);
        var t = o.TelefonEkle(stok: 5);
        var k = new Kilif { Ad = "Kılıf", SatisFiyati = 100, StokAdedi = 1 };
        o.YoneticiGirisi();
        o.S.Urunler.Ekle(k);
        o.S.Kimlik.CikisYap();
        o.MusteriGirisi();

        // Sepete eklendikten sonra kilif baska bir satista bitmis gibi: sepette 2, stokta 1
        var sepet = SepetOlustur(t, 2);
        sepet.Ekle(k.Id, k.Ad, k.SatisFiyati, 1, 1);
        o.Db.ChangeTracker.Clear();
        var kilif = o.Db.Urunler.Single(u => u.Id == k.Id);
        kilif.StokAdedi = 0;
        o.Db.SaveChanges();
        o.Db.ChangeTracker.Clear();

        Assert.Throws<IsKuraliHatasi>(() => o.S.Siparis.SiparisVer(sepet, TestOrtami.Teslimat, TestOrtami.TestKarti));
        Assert.Throws<IsKuraliHatasi>(() => o.S.Siparis.SiparisVer(SepetOlustur(t, 1), TestOrtami.Teslimat,
            TestOrtami.TestKarti with { Numara = DemoOdeme.ReddedilenTestKarti }));

        Assert.Equal(5, o.VeritabanindanOku(t.Id).StokAdedi); // ilk kalemde dusulen stok geri alindi
        Assert.Empty(o.Db.Siparisler);
        Assert.Empty(o.Db.Satislar);
        Assert.False(sepet.BosMu);
    }

    [Fact]
    public void Eksik_teslimat_bilgisi_reddedilir()
    {
        using var o = new TestOrtami(demoVeri: false);
        var t = o.TelefonEkle();
        o.MusteriGirisi();
        Assert.Throws<IsKuraliHatasi>(() => o.S.Siparis.SiparisVer(SepetOlustur(t, 1), new TeslimatBilgisi("kısa", "05551234567"), TestOrtami.TestKarti));
        Assert.Throws<IsKuraliHatasi>(() => o.S.Siparis.SiparisVer(SepetOlustur(t, 1), TestOrtami.Teslimat with { Telefon = "123" }, TestOrtami.TestKarti));
        Assert.Throws<IsKuraliHatasi>(() => o.S.Siparis.SiparisVer(new Sepet(), TestOrtami.Teslimat, TestOrtami.TestKarti));
    }

    [Fact]
    public void Personel_siparis_veremez()
    {
        using var o = new TestOrtami(demoVeri: false);
        var t = o.TelefonEkle();
        o.SaticiGirisi();
        Assert.Throws<YetkisizErisimHatasi>(() => o.S.Siparis.SiparisVer(SepetOlustur(t, 1), TestOrtami.Teslimat, TestOrtami.TestKarti));
    }

    [Fact]
    public void Siparis_asama_asama_ilerler_teslimden_sonra_iptal_edilemez()
    {
        using var o = new TestOrtami(demoVeri: false);
        var t = o.TelefonEkle();
        o.MusteriGirisi();
        var siparis = o.S.Siparis.SiparisVer(SepetOlustur(t, 1), TestOrtami.Teslimat, TestOrtami.TestKarti).Single();
        o.S.Kimlik.CikisYap();

        o.SaticiGirisi();
        for (var i = 0; i < 3; i++)
            o.S.Siparis.Ilerlet(siparis.Id);
        var son = Assert.Single(o.S.Siparis.TumSiparisler());
        Assert.Equal(SiparisDurumu.TeslimEdildi, son.Durum);
        Assert.Throws<IsKuraliHatasi>(() => o.S.Siparis.Ilerlet(siparis.Id));
        Assert.Throws<IsKuraliHatasi>(() => o.S.Siparis.IptalEt(siparis.Id));
    }

    [Fact]
    public void Iptal_stogu_geri_ekler_ve_satisi_raporlardan_duser()
    {
        using var o = new TestOrtami(demoVeri: false);
        var t = o.TelefonEkle(stok: 5);
        o.MusteriGirisi();
        var siparis = o.S.Siparis.SiparisVer(SepetOlustur(t, 2), TestOrtami.Teslimat, TestOrtami.TestKarti).Single();

        o.S.Siparis.IptalEt(siparis.Id);

        Assert.Equal(5, o.VeritabanindanOku(t.Id).StokAdedi);
        Assert.Equal(SiparisDurumu.Iptal, o.S.Siparis.Siparislerim()[0].Durum);
        Assert.Empty(o.Db.Satislar);
    }

    [Fact]
    public void Musteri_baskasinin_siparisini_goremez_ve_iptal_edemez()
    {
        using var o = new TestOrtami(demoVeri: false);
        var t = o.TelefonEkle();
        o.MusteriGirisi();
        var siparis = o.S.Siparis.SiparisVer(SepetOlustur(t, 1), TestOrtami.Teslimat, TestOrtami.TestKarti).Single();
        o.S.Kimlik.CikisYap();

        o.S.KayitOl("Başka Müşteri", "baska@ornek.test", "Parola123", "Parola123");
        Assert.Empty(o.S.Siparis.Siparislerim());
        Assert.Throws<YetkisizErisimHatasi>(() => o.S.Siparis.IptalEt(siparis.Id));
    }
}
