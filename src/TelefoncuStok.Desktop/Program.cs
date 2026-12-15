using TelefoncuStok.Business;

namespace TelefoncuStok.Desktop;

// [KH-01] Masaustu surumunun baslangic noktasi.
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        var saat = TimeProvider.System;
        UygulamaBaslatici.Baslat(saat); // [KH-01a] SQLite veritabani + demo veriler

        using var db = UygulamaBaslatici.ContextOlustur();
        var servisler = new Servisler(db, saat);

        // Cikis yapilinca giris ekranina donulur.
        while (true)
        {
            using var giris = new GirisForm(servisler.Kimlik, servisler.Oturum);
            if (giris.ShowDialog() != DialogResult.OK)
                return;

            using var ana = new AnaForm(servisler);
            ana.ShowDialog();
            servisler.Kimlik.CikisYap();
            if (!ana.CikisIstendi)
                return;
        }
    }
}
