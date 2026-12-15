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

    // [KH-06c]
    public void Sil(T varlik)
    {
        Db.Set<T>().Remove(varlik);
        Kaydet();
    }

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

    public List<Satis> Sonlar(int adet) =>
        Db.Satislar.AsNoTracking().OrderByDescending(s => s.Tarih).ThenByDescending(s => s.Id).Take(adet).ToList();
}

public class KullaniciDeposu(StokDbContext db) : Depo<Kullanici>(db)
{
    public Kullanici? EpostaIleBul(string eposta) =>
        Db.Kullanicilar.AsNoTracking().FirstOrDefault(k => k.Eposta == eposta);
}
