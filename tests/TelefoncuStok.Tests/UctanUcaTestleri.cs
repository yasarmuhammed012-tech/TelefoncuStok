using TelefoncuStok.Domain;

namespace TelefoncuStok.Tests;

// Arayuzlerin kullandigi Servisler sinifi uzerinden tum akis tek testte denenir.
// Her senaryo hem SQLite (masaustu) hem bellek ici veritabaninda (web) calisir; boylece iki
// surumun ayni kodla dogru calistigi gorulur.
public class UctanUcaTestleri
{
    public static TheoryData<VeritabaniTuru> Veritabanlari => new() { VeritabaniTuru.Sqlite, VeritabaniTuru.BellekIci };

    [Theory]
    [MemberData(nameof(Veritabanlari))]
    public void Yonetici_urun_ekler_satici_satar_yonetici_raporda_gorur(VeritabaniTuru tur)
    {
        using var o = new TestOrtami(tur);

        // 1) Yonetici yeni kulaklik ekler
        o.YoneticiGirisi();
        var kulaklik = new Kulaklik { Ad = "Pods Pro", Marka = "Test", AlisFiyati = 2000, SatisFiyati = 3000, StokAdedi = 3, KritikStok = 1, UyumluModel = "Bluetooth", Kablosuz = true };
        o.S.Urunler.Ekle(kulaklik);
        o.S.Kimlik.CikisYap();

        // 2) Satici arar ve 2 adet satar; stok kritige iner, uyari gelir
        o.SaticiGirisi();
        var kritikUyarisi = false;
        o.S.Urunler.KritikStokOlustu += (_, e) => kritikUyarisi |= e.Urun.Id == kulaklik.Id;
        var bulunan = Assert.Single(o.S.Urunler.Listele("pods pro"));
        o.S.Satis.SatisYap(bulunan.Id, 2);
        Assert.True(kritikUyarisi);
        Assert.Throws<IsKuraliHatasi>(() => o.S.Satis.SatisYap(bulunan.Id, 2)); // 1 kaldi
        o.S.Kimlik.CikisYap();

        // 3) Yonetici raporda satisi ve kritik stogu gorur, stok girisi yapar
        o.YoneticiGirisi();
        var bugun = o.S.Rapor.Bugun();
        var enCok = o.S.Rapor.EnCokSatanlar(bugun, bugun);
        Assert.Contains(enCok, g => g.Ad.Contains("Pods Pro") && g.Adet == 2 && g.Ciro == 6000m && g.Kar == 2000m);
        Assert.Contains(o.S.Urunler.KritikStoktakiler(), u => u.Id == kulaklik.Id);

        o.S.Urunler.StokGirisi(kulaklik.Id, 10);
        Assert.Equal(11, o.VeritabanindanOku(kulaklik.Id).StokAdedi);
        Assert.DoesNotContain(o.S.Urunler.KritikStoktakiler(), u => u.Id == kulaklik.Id);
    }

    [Theory]
    [MemberData(nameof(Veritabanlari))]
    public void Demo_verisi_iki_veritabaninda_da_ayni_yuklenir(VeritabaniTuru tur)
    {
        using var o = new TestOrtami(tur);
        o.YoneticiGirisi();
        var urunler = o.S.Urunler.Listele();
        Assert.Equal(9, urunler.Count);
        Assert.Equal(3, urunler.OfType<Telefon>().Count());
        Assert.Equal(6, urunler.OfType<Aksesuar>().Count());
        Assert.Equal(15, o.S.Rapor.Ozet(o.S.Rapor.Bugun().AddDays(-13), o.S.Rapor.Bugun()).SatisSayisi);
    }

    [Theory]
    [MemberData(nameof(Veritabanlari))]
    public void Gecersiz_guncelleme_sonraki_kayitlara_karismaz(VeritabaniTuru tur)
    {
        using var o = new TestOrtami(tur, demoVeri: false);
        var t = o.TelefonEkle(stok: 5);
        o.YoneticiGirisi();

        var bozuk = (Telefon)o.S.Urunler.Getir(t.Id);
        bozuk.SatisFiyati = 1; // alis 1000: zararina
        Assert.Throws<IsKuraliHatasi>(() => o.S.Urunler.Guncelle(bozuk));

        o.S.Satis.SatisYap(t.Id, 1); // sonraki kayit bozuk degeri tasimamali
        var okunan = o.VeritabanindanOku(t.Id);
        Assert.Equal((1500m, 4), (okunan.SatisFiyati, okunan.StokAdedi));
    }

    [Theory]
    [MemberData(nameof(Veritabanlari))]
    public void Musteri_uye_olur_siparis_verir_dukkan_hazirlar_ve_raporda_gorur(VeritabaniTuru tur)
    {
        using var o = new TestOrtami(tur);
        var bugun = o.S.Rapor.Bugun();
        o.YoneticiGirisi();
        var onceki = o.S.Rapor.Ozet(bugun, bugun);
        o.S.Kimlik.CikisYap();

        // 1) Ziyaretci vitrinden sepete ekler, sonra uye olur
        var sepet = new Sepet();
        var kilif = o.S.Urunler.Katalog("şeffaf", dukkanId: Dukkan.Merkez).Single();
        sepet.Ekle(kilif.Id, kilif.Ad, kilif.Fiyat, 2, kilif.Stok);
        o.S.KayitOl("Yeni Müşteri", "yeni@ornek.test", "Parola123", "Parola123");

        // 2) Siparis verir
        var siparis = o.S.Siparis.SiparisVer(sepet, TestOrtami.Teslimat, TestOrtami.TestKarti).Single();
        Assert.Equal(698m, siparis.Toplam);
        o.S.Kimlik.CikisYap();

        // 3) Satici siparisi gorur ve hazirlar
        o.SaticiGirisi();
        Assert.Contains(o.S.Siparis.TumSiparisler(), s => s.Id == siparis.Id && s.MusteriAdi == "Yeni Müşteri");
        o.S.Siparis.Ilerlet(siparis.Id);
        o.S.Kimlik.CikisYap();

        // 4) Yonetici raporda online satisi gorur; stok dustu
        o.YoneticiGirisi();
        var sonraki = o.S.Rapor.Ozet(bugun, bugun);
        Assert.Equal(onceki.Ciro + 698m, sonraki.Ciro);
        Assert.Equal(kilif.Stok - 2, o.VeritabanindanOku(kilif.Id).StokAdedi);
    }
}
