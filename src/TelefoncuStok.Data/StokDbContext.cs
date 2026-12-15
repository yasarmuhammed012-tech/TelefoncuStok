using Microsoft.EntityFrameworkCore;
using TelefoncuStok.Domain;

namespace TelefoncuStok.Data;

// [KH-01c] Veritabani modeli. Masaustu ve testler SQLite, web surumu bellek ici veritabani kullanir;
// model ikisinde de aynidir.
public class StokDbContext(DbContextOptions<StokDbContext> options) : DbContext(options)
{
    public DbSet<Urun> Urunler => Set<Urun>();
    public DbSet<Satis> Satislar => Set<Satis>();
    public DbSet<Kullanici> Kullanicilar => Set<Kullanici>();
    public DbSet<Siparis> Siparisler => Set<Siparis>();
    public DbSet<Dukkan> Dukkanlar => Set<Dukkan>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        // Tek tablo kalitimi (TPH): Telefon, Kilif, SarjAleti ve Kulaklik ayni "Urunler" tablosunda.
        // "Tur" sutunu satirin hangi sinifa ait oldugunu soyler; ture ozel sutunlar digerlerinde bos kalir.
        model.Entity<Urun>(e =>
        {
            e.HasDiscriminator<string>("Tur")
                .HasValue<Telefon>("Telefon")
                .HasValue<Kilif>("Kilif")
                .HasValue<SarjAleti>("SarjAleti")
                .HasValue<Kulaklik>("Kulaklik");
            e.Property(u => u.Ad).HasMaxLength(100).IsRequired();
            e.Property(u => u.Marka).HasMaxLength(60);
            e.Property(u => u.Gorsel).HasMaxLength(200);
            // [KH-12a] Eski veritabanindaki urunler ilk dukkana (Telefoncu Merkez) baglanir.
            e.Property(u => u.DukkanId).HasDefaultValue(Dukkan.Merkez);
            e.HasIndex(u => u.DukkanId);
        });

        model.Entity<Dukkan>(e =>
        {
            e.Property(d => d.Id).ValueGeneratedNever(); // dukkan numaralari sabittir (1, 2, ...)
            e.Property(d => d.Ad).HasMaxLength(80).IsRequired();
            e.Property(d => d.Aciklama).HasMaxLength(200);
        });
        model.Entity<Aksesuar>().Property(a => a.UyumluModel).HasMaxLength(100);
        model.Entity<Telefon>().Property(t => t.Renk).HasMaxLength(40);
        model.Entity<Kilif>().Property(k => k.Malzeme).HasMaxLength(40);

        model.Entity<Kullanici>(e =>
        {
            e.HasIndex(k => k.Eposta).IsUnique();
            e.Property(k => k.Eposta).HasMaxLength(120).IsRequired();
            e.Property(k => k.AdSoyad).HasMaxLength(100).IsRequired();
        });

        // Urun silinirse satis kaydi kalir, yalnizca UrunId bosalir (raporlar bozulmaz).
        model.Entity<Satis>(e =>
        {
            e.HasOne<Urun>().WithMany().HasForeignKey(s => s.UrunId).OnDelete(DeleteBehavior.SetNull);
            e.HasIndex(s => s.Tarih);
            e.HasOne(s => s.Siparis).WithMany().HasForeignKey(s => s.SiparisId).OnDelete(DeleteBehavior.SetNull);
            e.Property(s => s.UrunAdi).HasMaxLength(200);
            e.Property(s => s.DukkanId).HasDefaultValue(Dukkan.Merkez);
            e.HasIndex(s => s.DukkanId);
        });

        // [KH-11d] Siparis ve kalemleri: siparis silinirse kalemleri de silinir.
        model.Entity<Siparis>(e =>
        {
            e.HasMany(s => s.Kalemler).WithOne().HasForeignKey(k => k.SiparisId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(s => s.MusteriId);
            e.HasIndex(s => s.DukkanId);
            e.Property(s => s.DukkanAdi).HasMaxLength(80);
            e.HasIndex(s => s.Tarih);
            e.Property(s => s.MusteriAdi).HasMaxLength(100);
            e.Property(s => s.TeslimatAdresi).HasMaxLength(300).IsRequired();
            e.Property(s => s.Telefon).HasMaxLength(20).IsRequired();
            e.Property(s => s.OdemeBilgisi).HasMaxLength(60);
        });
        model.Entity<SiparisKalemi>().Property(k => k.UrunAdi).HasMaxLength(200);
    }
}
