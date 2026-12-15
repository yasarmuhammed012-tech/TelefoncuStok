using TelefoncuStok.Business;
using TelefoncuStok.Domain;

namespace TelefoncuStok.Tests;

public class RaporTestleri
{
    [Fact]
    public void Satici_raporlari_goremez()
    {
        using var o = new TestOrtami();
        o.SaticiGirisi();
        var bugun = o.S.Rapor.Bugun();
        Assert.Throws<YetkisizErisimHatasi>(() => o.S.Rapor.Ozet(bugun, bugun));
    }

    [Fact]
    public void Ozet_ciro_kar_ve_adetleri_dogru_hesaplar()
    {
        using var o = new TestOrtami(demoVeri: false);
        var t = o.TelefonEkle(stok: 10, kritik: 2, alis: 1000, satis: 1500);
        o.YoneticiGirisi();
        o.S.Satis.SatisYap(t.Id, 2);          // ciro 3000, kar 1000
        o.S.Satis.SatisYap(t.Id, 1, 1300);    // ciro 1300, kar 300

        var bugun = o.S.Rapor.Bugun();
        var ozet = o.S.Rapor.Ozet(bugun, bugun);
        Assert.Equal(new RaporOzeti(2, 3, 4300m, 1300m, 7000m, 0), ozet);
    }

    [Fact]
    public void Tarih_araligi_disindaki_satislar_sayilmaz()
    {
        using var o = new TestOrtami(demoVeri: false);
        var t = o.TelefonEkle(stok: 10);
        o.YoneticiGirisi();
        o.S.Satis.SatisYap(t.Id, 1);                  // 14.12
        o.Saat.Simdi = o.Saat.Simdi.AddDays(1);
        o.S.Satis.SatisYap(t.Id, 2);                  // 15.12

        var ilkGun = new DateOnly(2026, 12, 14);
        Assert.Equal(1, o.S.Rapor.Ozet(ilkGun, ilkGun).SatilanAdet);
        Assert.Equal(3, o.S.Rapor.Ozet(ilkGun, ilkGun.AddDays(1)).SatilanAdet);
        Assert.Throws<IsKuraliHatasi>(() => o.S.Rapor.Ozet(ilkGun.AddDays(1), ilkGun));
    }

    [Fact]
    public void Gunluk_ciro_her_gun_icin_bir_deger_verir()
    {
        using var o = new TestOrtami(demoVeri: false);
        var t = o.TelefonEkle(stok: 10);
        o.YoneticiGirisi();
        o.S.Satis.SatisYap(t.Id, 1);

        var bugun = o.S.Rapor.Bugun();
        var gunluk = o.S.Rapor.Gunluk(bugun.AddDays(-6), bugun);
        Assert.Equal(7, gunluk.Count);
        Assert.Equal(1500m, gunluk[^1].Ciro);
        Assert.All(gunluk.SkipLast(1), g => Assert.Equal(0m, g.Ciro));
    }

    [Fact]
    public void Demo_verisinde_en_cok_satan_kilif_ve_kategoriler_toplami_ciroya_esittir()
    {
        using var o = new TestOrtami();
        o.YoneticiGirisi();
        var bugun = o.S.Rapor.Bugun();
        var bas = bugun.AddDays(-13);

        Assert.Equal("Spigen Şeffaf Kılıf (iPhone 15 uyumlu) - Silikon", o.S.Rapor.EnCokSatanlar(bas, bugun)[0].Ad);
        Assert.Equal(o.S.Rapor.Ozet(bas, bugun).Ciro, o.S.Rapor.KategoriBazli(bas, bugun).Sum(g => g.Ciro));
    }
}

public class KimlikTestleri
{
    [Fact]
    public void Dogru_bilgilerle_giris_yapilir_ve_rol_okunur()
    {
        using var o = new TestOrtami(demoVeri: false);
        o.S.Kimlik.GirisYap("  YONETICI@ornek.test ", Demo.Parola);
        Assert.True(o.S.Oturum.Acik);
        Assert.Equal(Rol.Yonetici, o.S.Oturum.Rol);

        o.S.Kimlik.CikisYap();
        Assert.False(o.S.Oturum.Acik);
    }

    [Fact]
    public void Yanlis_parola_ve_olmayan_hesap_ayni_mesaji_verir()
    {
        using var o = new TestOrtami(demoVeri: false);
        var yanlisParola = Assert.Throws<IsKuraliHatasi>(() => o.S.Kimlik.GirisYap(Demo.Yonetici, "yanlis"));
        var olmayanHesap = Assert.Throws<IsKuraliHatasi>(() => o.S.Kimlik.GirisYap("yok@ornek.test", "yanlis"));
        Assert.Equal(yanlisParola.Message, olmayanHesap.Message);
        Assert.False(o.S.Oturum.Acik);
    }

    [Fact]
    public void Parola_acik_saklanmaz_ve_her_ozet_farklidir()
    {
        var a = ParolaHasleyici.Hashle("Demo1234");
        var b = ParolaHasleyici.Hashle("Demo1234");
        Assert.DoesNotContain("Demo1234", a);
        Assert.NotEqual(a, b); // tuz (salt) her seferinde farkli
        Assert.True(ParolaHasleyici.Dogrula("Demo1234", a));
        Assert.False(ParolaHasleyici.Dogrula("demo1234", a));
        Assert.False(ParolaHasleyici.Dogrula("Demo1234", "bozuk-kayit"));
    }
}
