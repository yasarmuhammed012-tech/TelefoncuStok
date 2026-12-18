using System.Globalization;
using Microsoft.AspNetCore.Components;
using TelefoncuStok.Business;
using TelefoncuStok.Domain;

namespace TelefoncuStok.Web;

public static class Arayuz
{
    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    public static string RolAdi(Rol rol) => rol switch
    {
        Rol.Yonetici => "Yönetici",
        Rol.Satici => "Satıcı",
        _ => "Müşteri",
    };

    // Siparis durumuna gore rozet rengi (CSS sinifi).
    public static string DurumSinifi(SiparisDurumu d) => d switch
    {
        SiparisDurumu.Alindi => "durum-rozet mavi",
        SiparisDurumu.Hazirlaniyor => "durum-rozet sari",
        SiparisDurumu.Kargoda => "durum-rozet mor",
        SiparisDurumu.TeslimEdildi => "durum-rozet yesil",
        _ => "durum-rozet gri",
    };

    public static string Para(decimal tutar) => tutar.ToString("N2", Turkce) + " ₺";

    public static string Tarih(DateTime utc) =>
        DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToLocalTime().ToString("dd.MM.yyyy HH:mm", Turkce);

    // Yuzde: "%12,5" (Turkce yazim: isaret sayinin onunde).
    public static string Oran(decimal yuzde) => "%" + yuzde.ToString("0.0", Turkce);

    public static string Gun(DateOnly gun) => gun.ToString("dd.MM", Turkce);

    // "Ornek Yonetici" -> "ÖY"
    public static string BasHarfler(string ad)
    {
        var parcalar = ad.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parcalar.Length switch
        {
            0 => "?",
            1 => parcalar[0][..1],
            _ => $"{parcalar[0][0]}{parcalar[^1][0]}",
        };
    }

    // Kategori simgesi (gorseli olmayan urunlerde ve menude).
    public static string Simge(string kategori) => kategori switch
    {
        Kategoriler.Telefon => "📱",
        Kategoriler.Kilif => "🛡️",
        Kategoriler.SarjAleti => "🔌",
        Kategoriler.Kulaklik => "🎧",
        _ => "🛍️",
    };

    // CSS degerleri kulturden bagimsiz yazilir (Turkcede ondalik ayraci virguldur).
    public static string Yuzde(decimal deger, decimal enBuyuk) =>
        (enBuyuk <= 0 ? 0 : Math.Clamp(deger / enBuyuk, 0, 1) * 100).ToString("0.#", CultureInfo.InvariantCulture) + "%";
}

// Urun formunun ekrandaki taslagi. Kaydederken fabrika ile dogru alt sinif uretilir;
// boylece hatali bir degerde elimizdeki nesne yarim degismis olarak kalmaz.
public sealed class UrunTaslagi
{
    public int Id { get; set; }
    public string Kategori { get; set; } = Kategoriler.Telefon;
    public string Ad { get; set; } = "";
    public string Marka { get; set; } = "";
    public decimal AlisFiyati { get; set; }
    public decimal SatisFiyati { get; set; }
    public int StokAdedi { get; set; }
    public int KritikStok { get; set; } = 3;
    public int DepolamaGb { get; set; }
    public int RamGb { get; set; }
    public string Renk { get; set; } = "";
    public string UyumluModel { get; set; } = "";
    public string Malzeme { get; set; } = "";
    public int Watt { get; set; }
    public bool Kablosuz { get; set; }

    public static UrunTaslagi Olustur(Urun u)
    {
        var t = new UrunTaslagi
        {
            Id = u.Id, Kategori = u.Kategori, Ad = u.Ad, Marka = u.Marka, AlisFiyati = u.AlisFiyati,
            SatisFiyati = u.SatisFiyati, StokAdedi = u.StokAdedi, KritikStok = u.KritikStok,
        };
        switch (u)
        {
            case Telefon tel:
                (t.DepolamaGb, t.RamGb, t.Renk) = (tel.DepolamaGb, tel.RamGb, tel.Renk);
                break;
            case Aksesuar a:
                t.UyumluModel = a.UyumluModel;
                if (a is Kilif k) t.Malzeme = k.Malzeme;
                if (a is SarjAleti s) t.Watt = s.Watt;
                if (a is Kulaklik ku) t.Kablosuz = ku.Kablosuz;
                break;
        }
        return t;
    }

    public Urun Urune()
    {
        var u = UrunFabrikasi.Olustur(Kategori); // [KH-04b]
        u.Id = Id;
        u.Ad = Ad;
        u.Marka = Marka;
        u.AlisFiyati = AlisFiyati;
        u.SatisFiyati = SatisFiyati;
        u.StokAdedi = StokAdedi;
        u.KritikStok = KritikStok;
        switch (u)
        {
            case Telefon tel:
                (tel.DepolamaGb, tel.RamGb, tel.Renk) = (DepolamaGb, RamGb, Renk.Trim());
                break;
            case Aksesuar a:
                a.UyumluModel = UyumluModel.Trim();
                if (a is Kilif k) k.Malzeme = Malzeme.Trim();
                if (a is SarjAleti s) s.Watt = Watt;
                if (a is Kulaklik ku) ku.Kablosuz = Kablosuz;
                break;
        }
        return u;
    }
}

// Sayfalarin ortak tabani: is katmani hatalarini ekranda gosterilecek mesaja cevirir.
public abstract class SayfaTabani : ComponentBase
{
    [Inject] protected Servisler S { get; set; } = default!;
    [Inject] protected Sepet Sepet { get; set; } = default!;
    [Inject] protected Favoriler Favoriler { get; set; } = default!;
    [CascadingParameter] protected App Kabuk { get; set; } = default!;

    protected string? Hata { get; set; }
    protected string? Bilgi { get; set; }

    protected bool Dene(Action islem)
    {
        Hata = null;
        Bilgi = null;
        try
        {
            islem();
            return true;
        }
        catch (IsKuraliHatasi h)
        {
            Hata = h.Message;
        }
        catch (YetkisizErisimHatasi h)
        {
            Hata = h.Message;
        }
        return false;
    }

    // App'in birakdigi tek seferlik mesaji al (or. "Siparisiniz alindi").
    protected override void OnInitialized()
    {
        Yukle();
        if (Kabuk.Bildirim is { } mesaj)
        {
            Bilgi = mesaj;
            Kabuk.Bildirim = null;
        }
    }

    // Sayfanin ilk verisini yukler; alt siniflar ezer (override).
    protected virtual void Yukle() { }
}

// [KH-16] Magaza sayfasinin hangi durumda acilacagi: ust menuden ya da aramadan gelir.
// Liste = false ise vitrin (ana sayfa: kampanya bandi, urun seritleri) gosterilir.
public sealed record MagazaIstegi(
    string Arama = "",
    string? Kategori = null,
    string? Marka = null,
    int? DukkanId = null,
    bool Liste = false);
