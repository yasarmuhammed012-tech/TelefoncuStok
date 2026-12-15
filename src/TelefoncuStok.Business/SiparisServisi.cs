using TelefoncuStok.Data;
using TelefoncuStok.Domain;

namespace TelefoncuStok.Business;

public sealed record TeslimatBilgisi(string Adres, string Telefon);

public sealed record KartBilgisi(string KartSahibi, string Numara, int Ay, int Yil, string Cvc);

// [KH-11e] DEMO ODEME: gercek bir odeme sistemine baglanmaz, para cekilmez.
// Yalnizca kartin bicimi denetlenir (Luhn algoritmasi, son kullanma tarihi, CVC).
// Kart numarasi hicbir yerde saklanmaz; sipariste yalnizca son dort hane kalir.
public static class DemoOdeme
{
    // Odemenin reddedildigini gostermek icin ayrilmis test karti.
    public const string BasariliTestKarti = "4242 4242 4242 4242";
    public const string ReddedilenTestKarti = "4000 0000 0000 0002";

    public static string Onayla(KartBilgisi kart, DateTime simdiUtc)
    {
        var numara = new string((kart.Numara ?? "").Where(char.IsDigit).ToArray());
        if (string.IsNullOrWhiteSpace(kart.KartSahibi))
            throw new IsKuraliHatasi("Kart üzerindeki adı girin.");
        if (numara.Length is < 13 or > 19 || !LuhnGecerliMi(numara))
            throw new IsKuraliHatasi("Kart numarası geçersiz.");
        if (kart.Ay is < 1 or > 12 || kart.Yil is < 2000 or > 2100 ||
            new DateTime(kart.Yil, kart.Ay, 1).AddMonths(1) <= simdiUtc)
            throw new IsKuraliHatasi("Kartın son kullanma tarihi geçmiş ya da hatalı.");
        if ((kart.Cvc ?? "").Length is < 3 or > 4 || !kart.Cvc!.All(char.IsDigit))
            throw new IsKuraliHatasi("CVC 3 ya da 4 haneli olmalı.");
        if (numara == ReddedilenTestKarti.Replace(" ", ""))
            throw new IsKuraliHatasi("Ödeme reddedildi (demo test kartı). Başka bir kart deneyin.");
        return $"Kart •••• {numara[^4..]} (demo)";
    }

    // Kart numaralarindaki kontrol hanesi algoritmasi: yanlis yazilan numaralarin cogunu yakalar.
    public static bool LuhnGecerliMi(string rakamlar)
    {
        var toplam = 0;
        var ikile = false;
        for (var i = rakamlar.Length - 1; i >= 0; i--)
        {
            var r = rakamlar[i] - '0';
            if (ikile)
            {
                r *= 2;
                if (r > 9) r -= 9;
            }
            toplam += r;
            ikile = !ikile;
        }
        return toplam % 10 == 0;
    }
}

// [KH-11] MUSTERI SIPARISLERI
public sealed class SiparisServisi(
    SiparisDeposu siparisler,
    UrunDeposu urunler,
    SatisDeposu satislar,
    UrunServisi urunServisi,
    OturumYoneticisi oturum,
    TimeProvider saat)
{
    // [KH-11d] SIPARIS AKISI
    //  1) Sepet, teslimat ve kart denetlenir (kart: DemoOdeme, para cekilmez)
    //  2) Her kalem icin urun guncel haliyle okunur ve stoktan dusulur (yetersizse hicbir sey yazilmaz)
    //  3) Siparis + kalemleri + her kalem icin bir Satis kaydi TEK SaveChanges ile yazilir;
    //     boylece online satislar da raporlarda gorunur
    //  4) Sepet bosaltilir, stogu kritige inen urunler icin uyari olayi tetiklenir
    public Siparis SiparisVer(Sepet sepet, TeslimatBilgisi teslimat, KartBilgisi kart)
    {
        oturum.MusteriGerekli();
        if (sepet.BosMu)
            throw new IsKuraliHatasi("Sepetiniz boş.");

        var adres = (teslimat.Adres ?? "").Trim();
        var telefon = new string((teslimat.Telefon ?? "").Where(char.IsDigit).ToArray());
        if (adres.Length < 10)
            throw new IsKuraliHatasi("Teslimat adresini eksiksiz yazın (en az 10 karakter).");
        if (telefon.Length is < 10 or > 11)
            throw new IsKuraliHatasi("Telefon numarası 10 ya da 11 haneli olmalı.");

        var simdi = saat.GetUtcNow().UtcDateTime;
        var odeme = DemoOdeme.Onayla(kart, simdi);

        var siparis = new Siparis
        {
            MusteriId = oturum.KullaniciId,
            MusteriAdi = oturum.AdSoyad,
            Tarih = simdi,
            Durum = SiparisDurumu.Alindi,
            TeslimatAdresi = adres,
            Telefon = telefon,
            OdemeBilgisi = odeme,
        };
        var degisenler = new List<Urun>();
        var yeniSatislar = new List<Satis>();
        try
        {
            foreach (var kalem in sepet.Kalemler)
            {
                var urun = urunler.Bul(kalem.UrunId)
                    ?? throw new IsKuraliHatasi($"'{kalem.UrunAdi}' artık satılmıyor. Sepetten çıkarın.");
                urun.StokDusur(kalem.Adet);
                degisenler.Add(urun);

                // Fiyat sepete eklendigi andaki degil, siparis anindaki guncel fiyattir.
                siparis.Kalemler.Add(new SiparisKalemi
                {
                    UrunId = urun.Id,
                    UrunAdi = urun.DetayBilgisi(),
                    Adet = kalem.Adet,
                    BirimFiyat = urun.SatisFiyati,
                });
                yeniSatislar.Add(new Satis
                {
                    UrunId = urun.Id,
                    UrunAdi = urun.DetayBilgisi(),
                    Kategori = urun.Kategori,
                    Adet = kalem.Adet,
                    BirimFiyat = urun.SatisFiyati,
                    BirimAlisFiyati = urun.AlisFiyati,
                    Tarih = simdi,
                    SaticiId = oturum.KullaniciId,
                    SaticiAdi = "Online: " + oturum.AdSoyad,
                });
            }
        }
        catch
        {
            // Onceki kalemlerde dusulen stoklar izleniyordu; hicbiri veritabanina gitmesin.
            urunler.DegisiklikleriAt();
            throw;
        }

        siparisler.Ekle(siparis, yeniSatislar); // [KH-11d] tek SaveChanges
        sepet.Bosalt();
        foreach (var urun in degisenler)
            urunServisi.KritikStokDenetle(urun);
        return siparis;
    }

    // [KH-11f] Musterinin kendi siparisleri.
    public List<Siparis> Siparislerim()
    {
        oturum.MusteriGerekli();
        return siparisler.Musterinin(oturum.KullaniciId);
    }

    // [KH-11g] Dukkan: gelen tum siparisler.
    public List<Siparis> TumSiparisler()
    {
        oturum.PersonelGerekli();
        return siparisler.Tumu();
    }

    // [KH-11g] Dukkan: siparisi bir sonraki asamaya gecirir (Alindi -> Hazirlaniyor -> Kargoda -> Teslim edildi).
    public void Ilerlet(int siparisId)
    {
        oturum.PersonelGerekli();
        var siparis = siparisler.KalemleriyleBul(siparisId) ?? throw new IsKuraliHatasi("Sipariş bulunamadı.");
        siparis.Ilerlet();
        siparisler.Kaydet();
    }

    // [KH-11h] Iptal: stoklar geri eklenir, siparise ait satis kayitlari silinir (raporlardan dusulur).
    // Dukkan calisani her siparisi, musteri yalnizca kendi siparisini iptal edebilir.
    public void IptalEt(int siparisId)
    {
        oturum.GirisGerekli();
        var siparis = siparisler.KalemleriyleBul(siparisId) ?? throw new IsKuraliHatasi("Sipariş bulunamadı.");
        if (oturum.Rol == Rol.Musteri && siparis.MusteriId != oturum.KullaniciId)
            throw new YetkisizErisimHatasi("Bu sipariş size ait değil.");

        siparis.IptalEt();
        foreach (var kalem in siparis.Kalemler)
            if (kalem.UrunId is int urunId && urunler.Bul(urunId) is { } urun)
                urun.StokEkle(kalem.Adet);
        foreach (var satis in satislar.SipariseAitler(siparisId))
            satislar.Kaldir(satis);
        siparisler.Kaydet();
    }
}
