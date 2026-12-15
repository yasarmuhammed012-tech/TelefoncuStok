namespace TelefoncuStok.Domain;

// [KH-00] TUM URUNLERIN ATASI (soyut sinif)
//  - Soyutlama: "abstract" oldugu icin dogrudan "new Urun()" yapilamaz.
//  - Kapsulleme: alanlar private; hatali degerler set bloklarinda engellenir.
//    EF Core veritabanindan okurken bu alanlara (_ad, _alisFiyati...) dogrudan yazar.
//  - Cok bicimlilik: Kategori ve DetayBilgisi() alt siniflarda farkli calisir.
// Veritabaninda tum turler tek tabloda tutulur (TPH: table-per-hierarchy), "Tur" sutunu sinifi belirler.
public abstract class Urun
{
    private string _ad = "";
    private string _marka = "";
    private decimal _alisFiyati;
    private decimal _satisFiyati;
    private int _stokAdedi;
    private int _kritikStok = 3;

    public int Id { get; set; }

    // Urunun ait oldugu dukkan (pazaryeri).
    public int DukkanId { get; set; }

    public string Ad
    {
        get => _ad;
        set => _ad = string.IsNullOrWhiteSpace(value)
            ? throw new IsKuraliHatasi("Ürün adı boş olamaz.")
            : value.Trim();
    }

    public string Marka
    {
        get => _marka;
        set => _marka = (value ?? "").Trim();
    }

    public decimal AlisFiyati
    {
        get => _alisFiyati;
        set => _alisFiyati = value < 0 ? throw new IsKuraliHatasi("Alış fiyatı negatif olamaz.") : value;
    }

    public decimal SatisFiyati
    {
        get => _satisFiyati;
        set => _satisFiyati = value < 0 ? throw new IsKuraliHatasi("Satış fiyatı negatif olamaz.") : value;
    }

    public int StokAdedi
    {
        get => _stokAdedi;
        set => _stokAdedi = value < 0 ? throw new IsKuraliHatasi("Stok adedi negatif olamaz.") : value;
    }

    // [KH-13a] Vitrinde gosterilen gorselin web adresi (or. "gorseller/iphone-15.jpg"). Bos olabilir.
    private string? _gorsel;
    public string? Gorsel
    {
        get => _gorsel;
        set => _gorsel = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    public int KritikStok
    {
        get => _kritikStok;
        set => _kritikStok = value < 0 ? throw new IsKuraliHatasi("Kritik stok seviyesi negatif olamaz.") : value;
    }

    // Hesaplanan ozellikler: setter olmadigi icin veritabanina yazilmaz.
    public bool KritikMi => StokAdedi <= KritikStok;
    public decimal BirimKar => SatisFiyati - AlisFiyati;
    public decimal StokDegeri => AlisFiyati * StokAdedi;

    // [KH-14a] Kar yuzdesi (marj): satis fiyatinin yuzde kaci kar olarak kalir.
    // Ornek: alis 80, satis 100 -> birim kar 20 -> %20.
    public decimal KarYuzdesi => SatisFiyati == 0 ? 0 : Math.Round(BirimKar / SatisFiyati * 100, 1);

    // Her alt sinif kendi kategorisini soylemek ZORUNDA.
    public abstract string Kategori { get; }

    // Alt siniflar kendi teknik bilgisini ekleyerek ezer (override).
    public virtual string DetayBilgisi() => $"{Marka} {Ad}".Trim();

    // [KH-07c] Satista stoktan dusme. Stok yetersizse hicbir sey degismeden hata firlatilir.
    public void StokDusur(int adet)
    {
        if (adet <= 0)
            throw new IsKuraliHatasi("Satış adedi 0'dan büyük olmalı.");
        if (adet > StokAdedi)
            throw new IsKuraliHatasi($"Yetersiz stok: '{Ad}' için stokta {StokAdedi} adet var, {adet} adet istendi.");
        StokAdedi -= adet;
    }

    // [KH-10c] Mal kabulunde stok artirma.
    public void StokEkle(int adet)
    {
        if (adet <= 0)
            throw new IsKuraliHatasi("Eklenecek adet 0'dan büyük olmalı.");
        StokAdedi += adet;
    }

    public override string ToString() => $"{DetayBilgisi()}  (Stok: {StokAdedi})";
}

// Telefon "bir" Urun'dur (kalitim).
public class Telefon : Urun
{
    public int DepolamaGb { get; set; }
    public int RamGb { get; set; }
    public string Renk { get; set; } = "";

    public override string Kategori => Kategoriler.Telefon;

    public override string DetayBilgisi() =>
        $"{base.DetayBilgisi()} - {DepolamaGb} GB / {RamGb} GB RAM {Renk}".Trim();
}

// Ara soyut sinif (cok seviyeli kalitim): kilif, sarj aleti ve kulakligin ortak ozelligi burada.
public abstract class Aksesuar : Urun
{
    public string UyumluModel { get; set; } = "";

    public override string DetayBilgisi() =>
        string.IsNullOrWhiteSpace(UyumluModel) ? base.DetayBilgisi() : $"{base.DetayBilgisi()} ({UyumluModel} uyumlu)";
}

public class Kilif : Aksesuar
{
    public string Malzeme { get; set; } = "";

    public override string Kategori => Kategoriler.Kilif;

    public override string DetayBilgisi() =>
        string.IsNullOrWhiteSpace(Malzeme) ? base.DetayBilgisi() : $"{base.DetayBilgisi()} - {Malzeme}";
}

public class SarjAleti : Aksesuar
{
    public int Watt { get; set; }

    public override string Kategori => Kategoriler.SarjAleti;

    public override string DetayBilgisi() => Watt > 0 ? $"{base.DetayBilgisi()} - {Watt}W" : base.DetayBilgisi();
}

public class Kulaklik : Aksesuar
{
    public bool Kablosuz { get; set; }

    public override string Kategori => Kategoriler.Kulaklik;

    public override string DetayBilgisi() => $"{base.DetayBilgisi()} - {(Kablosuz ? "Kablosuz" : "Kablolu")}";
}

public static class Kategoriler
{
    public const string Telefon = "Telefon";
    public const string Kilif = "Kılıf";
    public const string SarjAleti = "Şarj Aleti";
    public const string Kulaklik = "Kulaklık";

    public static readonly IReadOnlyList<string> Tumu = [Telefon, Kilif, SarjAleti, Kulaklik];
}

// [KH-04b] FABRIKA deseni: kategori adindan dogru alt sinifin nesnesini uretir.
public static class UrunFabrikasi
{
    public static Urun Olustur(string kategori) => kategori switch
    {
        Kategoriler.Telefon => new Telefon(),
        Kategoriler.Kilif => new Kilif(),
        Kategoriler.SarjAleti => new SarjAleti(),
        Kategoriler.Kulaklik => new Kulaklik(),
        _ => throw new IsKuraliHatasi($"Bilinmeyen kategori: {kategori}"),
    };
}
