using TelefoncuStok.Domain;

namespace TelefoncuStok.Business;

// [KH-14b] Calisan urun listesindeki filtreler.
public enum StokDurumu { Tumu, Stokta, Kritik, Tukendi }

public enum UrunSiralama { Ad, EnCokSatan, KarYuzdesiYuksek, KarYuzdesiDusuk, FiyatArtan, FiyatAzalan, StokAz }

public sealed record UrunFiltresi(
    string? Arama = null,
    string? Kategori = null,
    string? Marka = null,
    StokDurumu Stok = StokDurumu.Tumu,
    decimal? EnAzFiyat = null,
    decimal? EnCokFiyat = null,
    UrunSiralama Siralama = UrunSiralama.Ad);

// [KH-14c] Bir urunun gelis (alis) fiyati, kar yuzdesi ve son gunlerde kac adet sattigi.
public sealed record UrunPerformansi(Urun Urun, int SatilanAdet, decimal Ciro, decimal Kar)
{
    public decimal KarYuzdesi => Urun.KarYuzdesi;
}

// [KH-15a] Musteri vitrinindeki filtreler.
public enum KatalogSiralama { Onerilen, FiyatArtan, FiyatAzalan, AdAZ }

public sealed record KatalogFiltresi(
    string? Arama = null,
    string? Kategori = null,
    int? DukkanId = null,
    IReadOnlyCollection<string>? Markalar = null,
    decimal? EnAzFiyat = null,
    decimal? EnCokFiyat = null,
    bool YalnizStokta = false,
    KatalogSiralama Siralama = KatalogSiralama.Onerilen);
