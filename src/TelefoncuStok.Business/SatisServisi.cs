using TelefoncuStok.Data;
using TelefoncuStok.Domain;

namespace TelefoncuStok.Business;

// [KH-07] SATIS IS KURALLARI
public sealed class SatisServisi(
    UrunDeposu urunler,
    SatisDeposu satislar,
    UrunServisi urunServisi,
    OturumYoneticisi oturum,
    TimeProvider saat)
{
    // [KH-07b] SATIS AKISI
    //  1) Urun veritabanindan guncel haliyle okunur (ekrandaki bilgi eski olabilir)
    //  2) Urun.StokDusur(): stok yetersizse hata, hicbir sey degismez         -> [KH-07c]
    //  3) Satis kaydi ve yeni stok TEK SaveChanges ile yazilir (bolunmez islem) -> [KH-07d]
    //  4) Stok kritik seviyeye indiyse uyari olayi tetiklenir                  -> [KH-08b]
    public Satis SatisYap(int urunId, int adet, decimal? ozelFiyat = null)
    {
        oturum.PersonelGerekli();
        var urun = urunler.Bul(urunId) ?? throw new IsKuraliHatasi("Ürün bulunamadı (silinmiş olabilir).");
        oturum.KendiDukkani(urun.DukkanId); // [KH-12c] baska dukkanin urunu satilamaz

        var fiyat = ozelFiyat ?? urun.SatisFiyati;
        if (fiyat <= 0)
            throw new IsKuraliHatasi("Satış fiyatı 0'dan büyük olmalı.");
        // Indirim yetkisi: satici maliyetin altina inemez, yonetici inebilir.
        if (fiyat < urun.AlisFiyati && oturum.Rol != Rol.Yonetici)
            throw new YetkisizErisimHatasi("Alış fiyatının altında satışı yalnızca yönetici yapabilir.");

        urun.StokDusur(adet);

        var satis = new Satis
        {
            UrunId = urun.Id,
            DukkanId = urun.DukkanId,
            UrunAdi = urun.DetayBilgisi(),
            Kategori = urun.Kategori,
            Adet = adet,
            BirimFiyat = fiyat,
            BirimAlisFiyati = urun.AlisFiyati,
            Tarih = saat.GetUtcNow().UtcDateTime,
            SaticiId = oturum.KullaniciId,
            SaticiAdi = oturum.AdSoyad,
        };
        satislar.Ekle(satis); // [KH-07d] urunun yeni stogu da ayni SaveChanges ile yazilir

        urunServisi.KritikStokDenetle(urun);
        return satis;
    }

    public List<Satis> SonSatislar(int adet = 15)
    {
        return satislar.Sonlar(adet, oturum.CalisanDukkani());
    }
}
