namespace TelefoncuStok.Domain;

public enum SiparisDurumu
{
    Alindi = 0,
    Hazirlaniyor = 1,
    Kargoda = 2,
    TeslimEdildi = 3,
    Iptal = 4,
}

// [KH-11a] MUSTERI SEPETI
// Veritabanina yazilmaz; musteri magazada gezerken bellekte tutulur. Kurallari kendi icindedir
// (kapsulleme): adet 1'den az olamaz, ayni urun iki satir olmaz, kalemler disaridan degistirilemez.
public sealed class Sepet
{
    private readonly List<SepetKalemi> _kalemler = [];

    public IReadOnlyList<SepetKalemi> Kalemler => _kalemler;
    public int UrunSayisi => _kalemler.Sum(k => k.Adet);
    public decimal Toplam => _kalemler.Sum(k => k.Toplam);
    public bool BosMu => _kalemler.Count == 0;

    // Ayni urun tekrar eklenirse adedi artar. azamiAdet: o an stokta olan miktar.
    public void Ekle(int urunId, string urunAdi, decimal birimFiyat, int adet, int azamiAdet, string dukkanAdi = "")
    {
        if (adet <= 0)
            throw new IsKuraliHatasi("Adet 0'dan büyük olmalı.");
        var kalem = _kalemler.FirstOrDefault(k => k.UrunId == urunId);
        var yeniAdet = (kalem?.Adet ?? 0) + adet;
        if (yeniAdet > azamiAdet)
            throw new IsKuraliHatasi($"Stokta yalnızca {azamiAdet} adet '{urunAdi}' var.");
        if (kalem is null)
            _kalemler.Add(new SepetKalemi(urunId, urunAdi, birimFiyat, adet, dukkanAdi));
        else
            kalem.Adet = yeniAdet;
    }

    public void AdetDegistir(int urunId, int adet)
    {
        var kalem = _kalemler.FirstOrDefault(k => k.UrunId == urunId)
            ?? throw new IsKuraliHatasi("Ürün sepette yok.");
        if (adet <= 0)
            _kalemler.Remove(kalem);
        else
            kalem.Adet = adet;
    }

    public void Cikar(int urunId) => _kalemler.RemoveAll(k => k.UrunId == urunId);

    public void Bosalt() => _kalemler.Clear();
}

// [KH-16c] MUSTERININ FAVORILERI (begendigi urunler). Sepet gibi bellekte tutulur.
// Ayni urun iki kez eklenmez; Degistir() eklenmisse cikarir, yoksa ekler (kalp dugmesi).
public sealed class Favoriler
{
    private readonly List<int> _urunler = [];

    public IReadOnlyList<int> Urunler => _urunler;
    public int Sayi => _urunler.Count;

    public bool Iceriyor(int urunId) => _urunler.Contains(urunId);

    // Eklendiyse true, cikarildiysa false doner.
    public bool Degistir(int urunId)
    {
        if (_urunler.Remove(urunId))
            return false;
        _urunler.Insert(0, urunId); // en son begenilen en ustte
        return true;
    }

    public void Cikar(int urunId) => _urunler.Remove(urunId);
}

public sealed class SepetKalemi(int urunId, string urunAdi, decimal birimFiyat, int adet, string dukkanAdi = "")
{
    public int UrunId { get; } = urunId;
    public string DukkanAdi { get; } = dukkanAdi;
    public string UrunAdi { get; } = urunAdi;
    public decimal BirimFiyat { get; } = birimFiyat;
    public int Adet { get; internal set; } = adet;
    public decimal Toplam => BirimFiyat * Adet;
}

// [KH-11d] Musterinin verdigi siparis. Durum gecisleri sinifin kendi kurallaridir.
// Sepette birden fazla dukkanin urunu varsa her dukkan icin ayri bir siparis olusur (KH-12d).
public class Siparis
{
    public int Id { get; set; }
    public int DukkanId { get; set; }
    public string DukkanAdi { get; set; } = "";
    public int MusteriId { get; set; }
    public string MusteriAdi { get; set; } = "";
    public DateTime Tarih { get; set; }
    public SiparisDurumu Durum { get; set; }
    public string TeslimatAdresi { get; set; } = "";
    public string Telefon { get; set; } = "";
    // Kartin yalnizca son dort hanesi tutulur (or. "Kart •••• 4242 (demo)").
    public string OdemeBilgisi { get; set; } = "";
    public List<SiparisKalemi> Kalemler { get; set; } = [];

    public decimal Toplam => Kalemler.Sum(k => k.Toplam);
    public int UrunSayisi => Kalemler.Sum(k => k.Adet);

    public bool IptalEdilebilirMi => Durum is SiparisDurumu.Alindi or SiparisDurumu.Hazirlaniyor;
    public bool IlerletilebilirMi => Durum is SiparisDurumu.Alindi or SiparisDurumu.Hazirlaniyor or SiparisDurumu.Kargoda;

    // Alindi -> Hazirlaniyor -> Kargoda -> TeslimEdildi
    public void Ilerlet()
    {
        if (!IlerletilebilirMi)
            throw new IsKuraliHatasi($"'{DurumAdi(Durum)}' durumundaki sipariş ilerletilemez.");
        Durum += 1;
    }

    public void IptalEt()
    {
        if (!IptalEdilebilirMi)
            throw new IsKuraliHatasi($"'{DurumAdi(Durum)}' durumundaki sipariş iptal edilemez.");
        Durum = SiparisDurumu.Iptal;
    }

    public static string DurumAdi(SiparisDurumu durum) => durum switch
    {
        SiparisDurumu.Alindi => "Alındı",
        SiparisDurumu.Hazirlaniyor => "Hazırlanıyor",
        SiparisDurumu.Kargoda => "Kargoda",
        SiparisDurumu.TeslimEdildi => "Teslim edildi",
        _ => "İptal edildi",
    };
}

public class SiparisKalemi
{
    public int Id { get; set; }
    public int SiparisId { get; set; }
    public int? UrunId { get; set; }
    public string UrunAdi { get; set; } = "";
    public int Adet { get; set; }
    public decimal BirimFiyat { get; set; }

    public decimal Toplam => BirimFiyat * Adet;
}
