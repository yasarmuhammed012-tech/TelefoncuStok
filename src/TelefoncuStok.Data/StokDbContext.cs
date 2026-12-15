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
            e.Property(s => s.UrunAdi).HasMaxLength(200);
        });
    }
}
