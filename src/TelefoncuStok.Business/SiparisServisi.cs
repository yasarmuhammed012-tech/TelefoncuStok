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
    DukkanDeposu dukkanlar,
    UrunServisi urunServisi,
    OturumYoneticisi oturum,
    TimeProvider saat)
{
    // [KH-11d] SIPARIS AKISI
    //  1) Sepet, teslimat ve kart denetlenir (kart: DemoOdeme, para cekilmez)
    //  2) Her kalem icin urun guncel haliyle okunur ve stoktan dusulur (yetersizse hicbir sey yazilmaz)
    //  3) [KH-12d] Kalemler dukkanlara gore gruplanir: her dukkan icin ayri bir siparis olusur,
    //     cunku her dukkan kendi siparisini kendisi hazirlar ve kargolar
    //  4) Siparisler + kalemleri + her kalem icin bir Satis kaydi TEK SaveChanges ile yazilir;
    //     boylece online satislar da ilgili dukkanin raporlarinda gorunur
    //  5) Sepet bosaltilir, stogu kritige inen urunler icin uyari olayi tetiklenir
    public List<Siparis> SiparisVer(Sepet sepet, TeslimatBilgisi teslimat, KartBilgisi kart)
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
        var dukkanAdlari = dukkanlar.Listele().ToDictionary(d => d.Id, d => d.Ad);

        var dukkanSiparisleri = new Dictionary<int, (Siparis Siparis, List<Satis> Satislar)>();
        var degisenler = new List<Urun>();
        try
        {
            foreach (var kalem in sepet.Kalemler)
            {
                var urun = urunler.Bul(kalem.UrunId)
                    ?? throw new IsKuraliHatasi($"'{kalem.UrunAdi}' artık satılmıyor. Sepetten çıkarın.");
                urun.StokDusur(kalem.Adet);
                degisenler.Add(urun);

                if (!dukkanSiparisleri.TryGetValue(urun.DukkanId, out var grup))
                {
                    grup = (new Siparis
                    {
                        DukkanId = urun.DukkanId,
                        DukkanAdi = dukkanAdlari.GetValueOrDefault(urun.DukkanId, ""),
                        MusteriId = oturum.KullaniciId,
                        MusteriAdi = oturum.AdSoyad,
                        Tarih = simdi,
                        Durum = SiparisDurumu.Alindi,
                        TeslimatAdresi = adres,
                        Telefon = telefon,
                        OdemeBilgisi = odeme,
                    }, new List<Satis>());
                    dukkanSiparisleri[urun.DukkanId] = grup;
                }

                // Fiyat sepete eklendigi andaki degil, siparis anindaki guncel fiyattir.
                grup.Siparis.Kalemler.Add(new SiparisKalemi
                {
                    UrunId = urun.Id,
                    UrunAdi = urun.DetayBilgisi(),
                    Adet = kalem.Adet,
                    BirimFiyat = urun.SatisFiyati,
                });
                grup.Satislar.Add(new Satis
                {
                    UrunId = urun.Id,
                    DukkanId = urun.DukkanId,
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

        siparisler.Ekle(dukkanSiparisleri.Values); // [KH-11d] tek SaveChanges
        sepet.Bosalt();
        foreach (var urun in degisenler)
            urunServisi.KritikStokDenetle(urun);
        return dukkanSiparisleri.Values.Select(g => g.Siparis).ToList();
    }

    // [KH-11f] Musterinin kendi siparisleri (tum dukkanlardan).
    public List<Siparis> Siparislerim()
    {
        oturum.MusteriGerekli();
        return siparisler.Musterinin(oturum.KullaniciId);
    }

    // [KH-11g] Dukkan: yalnizca kendi dukkanina gelen siparisler.
    public List<Siparis> TumSiparisler() => siparisler.Dukkanin(oturum.CalisanDukkani());

    // [KH-11g] Dukkan: siparisi bir sonraki asamaya gecirir (Alindi -> Hazirlaniyor -> Kargoda -> Teslim edildi).
    public void Ilerlet(int siparisId)
    {
        oturum.PersonelGerekli();
        var siparis = siparisler.KalemleriyleBul(siparisId) ?? throw new IsKuraliHatasi("Sipariş bulunamadı.");
        oturum.KendiDukkani(siparis.DukkanId);
        siparis.Ilerlet();
        siparisler.Kaydet();
    }

    // [KH-11h] Iptal: stoklar geri eklenir, siparise ait satis kayitlari silinir (raporlardan dusulur).
    // Dukkan calisani kendi dukkaninin siparisini, musteri yalnizca kendi siparisini iptal edebilir.
    public void IptalEt(int siparisId)
    {
        oturum.GirisGerekli();
        var siparis = siparisler.KalemleriyleBul(siparisId) ?? throw new IsKuraliHatasi("Sipariş bulunamadı.");
        if (oturum.Rol == Rol.Musteri)
        {
            if (siparis.MusteriId != oturum.KullaniciId)
                throw new YetkisizErisimHatasi("Bu sipariş size ait değil.");
        }
        else
            oturum.KendiDukkani(siparis.DukkanId);

        siparis.IptalEt();
        foreach (var kalem in siparis.Kalemler)
            if (kalem.UrunId is int urunId && urunler.Bul(urunId) is { } urun)
                urun.StokEkle(kalem.Adet);
        foreach (var satis in satislar.SipariseAitler(siparisId))
            satislar.Kaldir(satis);
        siparisler.Kaydet();
    }
}
