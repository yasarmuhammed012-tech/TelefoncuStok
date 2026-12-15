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
    public Urun? Getir(int id) => Db.Urunler.AsNoTracking().FirstOrDefault(u => u.Id == id);

    // [KH-05c] Ekrandan gelen (izlenmeyen) nesnenin degerleri veritabanindaki kayda aktarilir.
    public void Guncelle(Urun yeni)
    {
        var mevcut = Bul(yeni.Id) ?? throw new IsKuraliHatasi("Ürün bulunamadı (silinmiş olabilir).");
        if (mevcut.GetType() != yeni.GetType())
            throw new IsKuraliHatasi("Ürünün kategorisi değiştirilemez.");
        Db.Entry(mevcut).CurrentValues.SetValues(yeni);
        Kaydet();
    }
}

public class SatisDeposu(StokDbContext db) : Depo<Satis>(db)
{
    // [KH-09d] [bas, bit) araligindaki satislar, yeniden eskiye.
    public List<Satis> Araliktakiler(DateTime basUtc, DateTime bitUtc) =>
        Db.Satislar.AsNoTracking()
            .Where(s => s.Tarih >= basUtc && s.Tarih < bitUtc)
            .OrderByDescending(s => s.Tarih)
            .ToList();

    // Siparis iptalinde silinmek uzere izlenen satis kayitlari.
    public List<Satis> SipariseAitler(int siparisId) =>
        Db.Satislar.Where(s => s.SiparisId == siparisId).ToList();

    public List<Satis> Sonlar(int adet) =>
        Db.Satislar.AsNoTracking().OrderByDescending(s => s.Tarih).ThenByDescending(s => s.Id).Take(adet).ToList();
}

public class KullaniciDeposu(StokDbContext db) : Depo<Kullanici>(db)
{
    public Kullanici? EpostaIleBul(string eposta) =>
        Db.Kullanicilar.AsNoTracking().FirstOrDefault(k => k.Eposta == eposta);

    public bool EpostaVarMi(string eposta) => Db.Kullanicilar.Any(k => k.Eposta == eposta);
}

public class SiparisDeposu(StokDbContext db) : Depo<Siparis>(db)
{
    // [KH-11d] Siparis, kalemleri ve satis kayitlari (ve dusulen stoklar) tek SaveChanges ile yazilir.
    public void Ekle(Siparis siparis, IEnumerable<Satis> satislar)
    {
        Db.Siparisler.Add(siparis);
        foreach (var s in satislar)
            s.Siparis = siparis; // EF, kayit sirasinda SiparisId'yi kendisi doldurur
        Db.Satislar.AddRange(satislar);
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

    public List<Siparis> Tumu() =>
        Db.Siparisler.AsNoTracking().Include(s => s.Kalemler)
            .OrderByDescending(s => s.Tarih).ThenByDescending(s => s.Id)
            .ToList();
}
