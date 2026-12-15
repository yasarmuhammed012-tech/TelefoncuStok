namespace TelefoncuStok.Domain;

public enum Rol
{
    Satici = 0,
    Yonetici = 1,
    Musteri = 2,
}

public class Kullanici
{
    public int Id { get; set; }
    public string AdSoyad { get; set; } = "";
    public string Eposta { get; set; } = "";
    public string ParolaHash { get; set; } = "";
    public Rol Rol { get; set; }
    public DateTime OlusturmaTarihi { get; set; }

    // Dukkan calisani mi (yonetici ya da satici)? Musteriler magazayi kullanir.
    public bool PersonelMi => Rol is Rol.Yonetici or Rol.Satici;
}

// Bir satis isleminin kaydi. Urun adi ve alis fiyati da kopyalanir; boylece urun sonradan
// silinse ya da fiyati degisse bile eski raporlar dogru kalir.
// Online siparisten gelen satislarda SiparisId doludur.
public class Satis
{
    public int Id { get; set; }
    public int? UrunId { get; set; }
    public int? SiparisId { get; set; }
    public Siparis? Siparis { get; set; }
    public string UrunAdi { get; set; } = "";
    public string Kategori { get; set; } = "";
    public int Adet { get; set; }
    public decimal BirimFiyat { get; set; }
    public decimal BirimAlisFiyati { get; set; }
    public DateTime Tarih { get; set; }
    public int SaticiId { get; set; }
    public string SaticiAdi { get; set; } = "";

    public decimal Toplam => BirimFiyat * Adet;
    public decimal Kar => (BirimFiyat - BirimAlisFiyati) * Adet;
}
