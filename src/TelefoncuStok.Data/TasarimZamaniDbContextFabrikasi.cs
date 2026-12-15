using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TelefoncuStok.Data;

// Yalnizca "dotnet ef migrations add ..." komutu icin: migration uretilirken kullanilan baglanti.
public class TasarimZamaniDbContextFabrikasi : IDesignTimeDbContextFactory<StokDbContext>
{
    public StokDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<StokDbContext>().UseSqlite("Data Source=tasarim.db").Options);
}
