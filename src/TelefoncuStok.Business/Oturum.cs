using System.Net.Mail;
using System.Security.Cryptography;
using TelefoncuStok.Data;
using TelefoncuStok.Domain;

namespace TelefoncuStok.Business;

// Giris yapan kullanicinin bilgisi. Yetki kontrolleri arayuzde degil, servislerde bununla yapilir.
public sealed class OturumYoneticisi
{
    public int KullaniciId { get; private set; }
    public string AdSoyad { get; private set; } = "";
    public Rol Rol { get; private set; }
    // [KH-12c] Calisanin dukkani (musteride bos).
    public int? DukkanId { get; private set; }
    public string DukkanAdi { get; private set; } = "";
    public bool Acik => KullaniciId != 0;

    public void Ac(int kullaniciId, string adSoyad, Rol rol, int? dukkanId = null, string dukkanAdi = "")
    {
        KullaniciId = kullaniciId;
        AdSoyad = adSoyad;
        Rol = rol;
        DukkanId = dukkanId;
        DukkanAdi = dukkanAdi;
    }

    public void Kapat()
    {
        KullaniciId = 0;
        AdSoyad = "";
        Rol = Rol.Satici;
        DukkanId = null;
        DukkanAdi = "";
    }

    // [KH-12c] Calisanin dukkani; her dukkan islemi bununla sinirlanir.
    public int CalisanDukkani()
    {
        PersonelGerekli();
        return DukkanId ?? throw new YetkisizErisimHatasi("Hesabınız bir dükkana bağlı değil.");
    }

    // Kayit baska bir dukkana aitse islem reddedilir (dukkanlar birbirinin verisini goremez).
    public void KendiDukkani(int kayitDukkanId)
    {
        if (kayitDukkanId != CalisanDukkani())
            throw new YetkisizErisimHatasi("Bu kayıt sizin dükkanınıza ait değil.");
    }

    public void GirisGerekli()
    {
        if (!Acik)
            throw new YetkisizErisimHatasi("Bu işlem için giriş yapmalısınız.");
    }

    // Dukkan calisani (yonetici ya da satici).
    public void PersonelGerekli()
    {
        GirisGerekli();
        if (Rol == Rol.Musteri)
            throw new YetkisizErisimHatasi("Bu ekran yalnızca dükkan çalışanları içindir.");
    }

    public void MusteriGerekli()
    {
        GirisGerekli();
        if (Rol != Rol.Musteri)
            throw new YetkisizErisimHatasi("Sipariş vermek için müşteri hesabıyla giriş yapmalısınız.");
    }

    public void YoneticiGerekli()
    {
        GirisGerekli();
        if (Rol != Rol.Yonetici)
            throw new YetkisizErisimHatasi("Bu işlemi yalnızca yönetici yapabilir.");
    }
}

// Parola veritabaninda acik yazilmaz: PBKDF2 (SHA-256) ile tuzlanmis ozeti saklanir.
public static class ParolaHasleyici
{
    // Web surumunde tarayici yavas oldugu icin dusurulur (yalnizca demo).
    public static int Tekrar { get; set; } = 100_000;

    public static string Hashle(string parola)
    {
        var tuz = RandomNumberGenerator.GetBytes(16);
        var ozet = Rfc2898DeriveBytes.Pbkdf2(parola, tuz, Tekrar, HashAlgorithmName.SHA256, 32);
        return $"{Tekrar}.{Convert.ToBase64String(tuz)}.{Convert.ToBase64String(ozet)}";
    }

    public static bool Dogrula(string parola, string kayitli)
    {
        var parcalar = kayitli.Split('.');
        if (parcalar.Length != 3 || !int.TryParse(parcalar[0], out var tekrar))
            return false;
        var tuz = Convert.FromBase64String(parcalar[1]);
        var beklenen = Convert.FromBase64String(parcalar[2]);
        var ozet = Rfc2898DeriveBytes.Pbkdf2(parola, tuz, tekrar, HashAlgorithmName.SHA256, beklenen.Length);
        return CryptographicOperations.FixedTimeEquals(ozet, beklenen);
    }
}

// [KH-01d] Giris ve cikis.
public sealed class KimlikServisi(KullaniciDeposu kullanicilar, DukkanDeposu dukkanlar, OturumYoneticisi oturum)
{
    public const string HataliGiris = "E-posta veya parola hatalı.";

    // Olmayan hesapta da parola ozeti hesaplanir; boylece yanit suresi bir e-postanin kayitli olup
    // olmadigini ele vermez. Iki durumda da ayni mesaj verilir.
    private static readonly Lazy<string> SahteOzet = new(() => ParolaHasleyici.Hashle("sahte-parola"));

    public void GirisYap(string eposta, string parola)
    {
        if (string.IsNullOrWhiteSpace(eposta) || string.IsNullOrEmpty(parola))
            throw new IsKuraliHatasi("E-posta ve parola girilmelidir.");

        var kullanici = kullanicilar.EpostaIleBul(eposta.Trim().ToLowerInvariant());
        var dogru = ParolaHasleyici.Dogrula(parola, kullanici?.ParolaHash ?? SahteOzet.Value);
        if (kullanici is null || !dogru)
            throw new IsKuraliHatasi(HataliGiris);

        var dukkan = kullanici.DukkanId is int id ? dukkanlar.Getir(id) : null;
        oturum.Ac(kullanici.Id, kullanici.AdSoyad, kullanici.Rol, kullanici.DukkanId, dukkan?.Ad ?? "");
    }

    public void CikisYap() => oturum.Kapat();

    // [KH-11b] Musteri kaydi: yalnizca musteri rolunde hesap acilir; personel hesabi kayitla olusmaz.
    public void KayitOl(string adSoyad, string eposta, string parola, string parolaTekrar, DateTime simdiUtc)
    {
        adSoyad = (adSoyad ?? "").Trim();
        eposta = (eposta ?? "").Trim().ToLowerInvariant();

        if (adSoyad.Length < 3)
            throw new IsKuraliHatasi("Ad soyad en az 3 karakter olmalı.");
        if (!EpostaGecerliMi(eposta))
            throw new IsKuraliHatasi("Geçerli bir e-posta adresi girin.");
        if (parola is null || parola.Length < 8 || !parola.Any(char.IsLetter) || !parola.Any(char.IsDigit))
            throw new IsKuraliHatasi("Parola en az 8 karakter olmalı ve harf ile rakam içermeli.");
        if (parola != parolaTekrar)
            throw new IsKuraliHatasi("Parolalar eşleşmiyor.");
        if (kullanicilar.EpostaVarMi(eposta))
            throw new IsKuraliHatasi("Bu e-posta adresiyle zaten bir hesap var.");

        var yeni = kullanicilar.Ekle(new Kullanici
        {
            AdSoyad = adSoyad,
            Eposta = eposta,
            ParolaHash = ParolaHasleyici.Hashle(parola),
            Rol = Rol.Musteri,
            OlusturmaTarihi = simdiUtc,
        });
        oturum.Ac(yeni.Id, yeni.AdSoyad, yeni.Rol);
    }

    private static bool EpostaGecerliMi(string eposta) =>
        eposta.Length <= 120 && MailAddress.TryCreate(eposta, out var adres) && adres.Address == eposta && eposta.Contains('.');
}
