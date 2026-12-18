using Microsoft.EntityFrameworkCore;
using TelefoncuStok.Domain;

namespace TelefoncuStok.Data;

// Genel depo: ortak ekle/guncelle/sil islemleri. Okumalar AsNoTracking ile yapilir;
// degisiklikler icin kayit once izlenen (tracked) hale getirilir.
public class Depo<T>(StokDbContext db) where T : class
{
    protected readonly StokDbContext Db = db;

    public List<T> Listele() => Db.Set<T>().AsNoTracking().ToList();

    // Degistirilmek uzere izlenen kaydi getirir.
    public T? Bul(int id) => Db.Set<T>().Find(id);

    public T Ekle(T varlik)
    {
        Db.Set<T>().Add(varlik);
        Kaydet();
        return varlik;
    }

    // Kaydetmeden silinmek uzere isaretler; birden fazla degisiklik tek Kaydet() ile yazilsin diye.
    public void Kaldir(T varlik) => Db.Set<T>().Remove(varlik);

    // [KH-06c]
    public void Sil(T varlik)
    {
        Db.Set<T>().Remove(varlik);
        Kaydet();
    }

    // Yarim kalan bir islemde izlenen (henuz yazilmamis) degisiklikleri atar.
    public void DegisiklikleriAt() => Db.ChangeTracker.Clear();

    // Tek SaveChanges = tek islem (transaction). Hata olursa izlenen degisiklikler atilir ki
    // yarim kalan bir islem sonraki kayitla birlikte veritabanina gitmesin.
    public void Kaydet()
    {
        try
        {
            Db.SaveChanges();
        }
        catch
        {
            Db.ChangeTracker.Clear();
            throw;
        }
    }
}

public class UrunDeposu(StokDbContext db) : Depo<Urun>(db)
{
    // [KH-12b] Bir dukkanin urunleri.
    public List<Urun> Dukkanin(int dukkanId) =>
        Db.Urunler.AsNoTracking().Where(u => u.DukkanId == dukkanId).ToList();

    public Urun? Getir(int id) => Db.Urunler.AsNoTracking().FirstOrDefault(u => u.Id == id);

    // [KH-05c] Ekrandan gelen (izlenmeyen) nesnenin degerleri veritabanindaki kayda aktarilir.
    public void Guncelle(Urun yeni)
    {
        var mevcut = Bul(yeni.Id) ?? throw new IsKuraliHatasi("Ürün bulunamadı (silinmiş olabilir).");
        if (mevcut.GetType() != yeni.GetType())
            throw new IsKuraliHatasi("Ürünün kategorisi değiştirilemez.");
        // [KH-13a] Urun formunda gorsel alani yok; bos gelirse mevcut gorsel korunur.
        yeni.Gorsel ??= mevcut.Gorsel;
        Db.Entry(mevcut).CurrentValues.SetValues(yeni);
        Kaydet();
    }
}

public class SatisDeposu(StokDbContext db) : Depo<Satis>(db)
{
    // [KH-16d] Tum dukkanlarda [bas, bit) araliginda her urunden satilan adet (vitrindeki "cok satanlar" icin).
    public Dictionary<int, int> UrunAdetleri(DateTime basUtc, DateTime bitUtc) =>
        Db.Satislar.AsNoTracking()
            .Where(s => s.UrunId != null && s.Tarih >= basUtc && s.Tarih < bitUtc)
            .GroupBy(s => s.UrunId!.Value)
            .Select(g => new { UrunId = g.Key, Adet = g.Sum(s => s.Adet) })
            .ToDictionary(x => x.UrunId, x => x.Adet);

    // [KH-09d] Bir dukkanin [bas, bit) araligindaki satislari, yeniden eskiye.
    public List<Satis> Araliktakiler(DateTime basUtc, DateTime bitUtc, int dukkanId) =>
        Db.Satislar.AsNoTracking()
            .Where(s => s.DukkanId == dukkanId && s.Tarih >= basUtc && s.Tarih < bitUtc)
            .OrderByDescending(s => s.Tarih)
            .ToList();

    // Siparis iptalinde silinmek uzere izlenen satis kayitlari.
    public List<Satis> SipariseAitler(int siparisId) =>
        Db.Satislar.Where(s => s.SiparisId == siparisId).ToList();

    public List<Satis> Sonlar(int adet, int dukkanId) =>
        Db.Satislar.AsNoTracking().Where(s => s.DukkanId == dukkanId).OrderByDescending(s => s.Tarih).ThenByDescending(s => s.Id).Take(adet).ToList();
}

public class KullaniciDeposu(StokDbContext db) : Depo<Kullanici>(db)
{
    public Kullanici? EpostaIleBul(string eposta) =>
        Db.Kullanicilar.AsNoTracking().FirstOrDefault(k => k.Eposta == eposta);

    public bool EpostaVarMi(string eposta) => Db.Kullanicilar.Any(k => k.Eposta == eposta);
}

public class SiparisDeposu(StokDbContext db) : Depo<Siparis>(db)
{
    // [KH-11d] Siparisler (dukkan basina bir tane), kalemleri, satis kayitlari ve dusulen stoklar
    // tek SaveChanges ile yazilir: ya hepsi ya hicbiri.
    public void Ekle(IEnumerable<(Siparis Siparis, List<Satis> Satislar)> siparisler)
    {
        foreach (var (siparis, satislar) in siparisler)
        {
            Db.Siparisler.Add(siparis);
            foreach (var s in satislar)
                s.Siparis = siparis; // EF, kayit sirasinda SiparisId'yi kendisi doldurur
            Db.Satislar.AddRange(satislar);
        }
        Kaydet();
    }

    // Kalemleriyle birlikte, degistirilmek uzere izlenen siparis.
    public Siparis? KalemleriyleBul(int id) =>
        Db.Siparisler.Include(s => s.Kalemler).FirstOrDefault(s => s.Id == id);

    public List<Siparis> Musterinin(int musteriId) =>
        Db.Siparisler.AsNoTracking().Include(s => s.Kalemler)
            .Where(s => s.MusteriId == musteriId)
            .OrderByDescending(s => s.Tarih).ThenByDescending(s => s.Id)
            .ToList();

    public List<Siparis> Dukkanin(int dukkanId) =>
        Db.Siparisler.AsNoTracking().Include(s => s.Kalemler)
            .Where(s => s.DukkanId == dukkanId)
            .OrderByDescending(s => s.Tarih).ThenByDescending(s => s.Id)
            .ToList();
}

public class DukkanDeposu(StokDbContext db) : Depo<Dukkan>(db)
{
    public Dukkan? Getir(int id) => Db.Dukkanlar.AsNoTracking().FirstOrDefault(d => d.Id == id);
}
