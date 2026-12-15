using TelefoncuStok.Business;
using TelefoncuStok.Domain;

namespace TelefoncuStok.Desktop;

// [KH-02] Ana pencere: solda menu, sagda secilen sayfa.
public sealed class AnaForm : Form
{
    private const int MenuGenisligi = 230;

    private readonly Servisler _s;
    private readonly Panel _icerik = new() { Dock = DockStyle.Fill, BackColor = Tema.Zemin, Padding = new Padding(28, 24, 28, 24) };
    private readonly FlowLayoutPanel _menu = new() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(0, 8, 0, 0) };
    private readonly List<Button> _menuDugmeleri = [];
    private readonly List<Action> _sayfaAcicilari = [];

    public bool CikisIstendi { get; private set; }

    public AnaForm(Servisler servisler)
    {
        _s = servisler;
        Text = $"Telefoncu Stok Takip — {servisler.Oturum.DukkanAdi}";
        Font = Tema.Govde;
        ForeColor = Tema.Metin;
        ClientSize = new Size(1280, 740);
        MinimumSize = new Size(1200, 680);
        StartPosition = FormStartPosition.CenterScreen;

        var oturum = servisler.Oturum;
        var cikis = Tema.IkincilDugme("Çıkış yap");

        var kenar = new Panel { Dock = DockStyle.Left, Width = MenuGenisligi, BackColor = Tema.Koyu };
        kenar.Controls.Add(_menu);
        kenar.Controls.Add(new Label
        {
            Text = "Telefoncu Stok",
            Font = Tema.AltBaslik,
            ForeColor = Color.White,
            Dock = DockStyle.Top,
            Height = 68,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(20, 0, 0, 0),
        });
        kenar.Controls.Add(KullaniciAlani(oturum.AdSoyad, oturum.Rol, oturum.DukkanAdi, cikis));

        Controls.Add(_icerik);
        Controls.Add(kenar);

        var urunler = new UrunlerSekmesi(servisler);
        SayfaEkle("Ürünler", urunler, urunler.Yenile);
        var satis = new SatisSekmesi(servisler);
        SayfaEkle("Satış", satis, satis.Yenile);
        var siparisler = new SiparislerSekmesi(servisler.Siparis);
        SayfaEkle("Siparişler", siparisler, siparisler.Yenile);

        // Menude gizlemek yalnizca kolayliktir; asil yetki kontrolu RaporServisi icindedir.
        if (oturum.Rol == Rol.Yonetici)
        {
            var rapor = new RaporlarSekmesi(servisler.Rapor, servisler.Urunler);
            SayfaEkle("Raporlar", rapor, rapor.Yenile);
        }

        _sayfaAcicilari[0]();

        cikis.Click += (_, _) =>
        {
            CikisIstendi = true;
            Close();
        };

        // [KH-08d] Kritik stok olayina abone ol; pencere kapaninca aboneligi birak.
        servisler.Urunler.KritikStokOlustu += KritikStokOlustu;
        Shown += (_, _) => AcilistaKritikStokUyarisi(); // [KH-08e]
    }

    // [KH-08d] Servis "stok kritik" diye haber verince calisir (urun ekleme/guncelleme ya da satistan sonra).
    private void KritikStokOlustu(object? sender, KritikStokEventArgs e)
    {
        var u = e.Urun;
        var mesaj = u.StokAdedi == 0
            ? $"'{u.DetayBilgisi()}' stokta kalmadı!"
            : $"'{u.DetayBilgisi()}' kritik seviyede.\nKalan: {u.StokAdedi} adet (kritik seviye: {u.KritikStok})";
        BeginInvoke(() => MessageBox.Show(this, mesaj + "\n\nSipariş vermeyi unutmayın.", "Kritik stok", MessageBoxButtons.OK, MessageBoxIcon.Warning));
    }

    // [KH-08e] Acilista kritik urunleri tek mesajda listele.
    private void AcilistaKritikStokUyarisi()
    {
        List<Urun> kritikler = [];
        if (!Arayuz.Dene(() => kritikler = _s.Urunler.KritikStoktakiler()) || kritikler.Count == 0)
            return;
        var liste = string.Join("\n", kritikler.Select(k => $"•  {k.DetayBilgisi()}  →  {k.StokAdedi} adet"));
        MessageBox.Show(this, "Stoğu kritik seviyede olan ürünler:\n\n" + liste, "Kritik stok", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private static Panel KullaniciAlani(string adSoyad, Rol rol, string dukkanAdi, Button cikis)
    {
        var alan = new Panel { Dock = DockStyle.Bottom, Height = 172, BackColor = Tema.KoyuAcik, Padding = new Padding(20, 14, 20, 14) };
        cikis.Dock = DockStyle.Bottom;
        alan.Controls.Add(cikis);
        alan.Controls.Add(new Label { Text = UygulamaSurumu.Metin, Font = Tema.Kucuk, ForeColor = Tema.BirincilSoluk, Dock = DockStyle.Bottom, Height = 22 });
        alan.Controls.Add(new Label { Text = Arayuz.RolAdi(rol), Font = Tema.Kucuk, ForeColor = Tema.BirincilSoluk, Dock = DockStyle.Top, Height = 22 });
        alan.Controls.Add(new Label { Text = "🏪 " + dukkanAdi, Font = Tema.KucukKalin, ForeColor = Color.White, Dock = DockStyle.Top, Height = 24, AutoEllipsis = true });
        alan.Controls.Add(new Label { Text = adSoyad, Font = Tema.KucukKalin, ForeColor = Color.White, Dock = DockStyle.Top, Height = 24, AutoEllipsis = true });
        return alan;
    }

    private void SayfaEkle(string ad, Control sayfa, Action? acilinca = null)
    {
        sayfa.Dock = DockStyle.Fill;
        sayfa.Visible = false;
        _icerik.Controls.Add(sayfa);

        var dugme = new Button
        {
            Text = ad,
            Width = MenuGenisligi,
            Height = 46,
            Margin = new Padding(0),
            FlatStyle = FlatStyle.Flat,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(16, 0, 0, 0),
            ForeColor = Color.White,
            Font = Tema.Govde,
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false,
        };
        dugme.FlatAppearance.BorderSize = 0;
        dugme.FlatAppearance.MouseOverBackColor = Tema.KoyuAcik;
        void Ac()
        {
            foreach (Control diger in _icerik.Controls)
                diger.Visible = diger == sayfa;
            foreach (var m in _menuDugmeleri)
                m.BackColor = m == dugme ? Tema.Birincil : Tema.Koyu;
            acilinca?.Invoke();
        }
        dugme.Click += (_, _) => Ac();
        _sayfaAcicilari.Add(Ac);
        _menuDugmeleri.Add(dugme);
        _menu.Controls.Add(dugme);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _s.Urunler.KritikStokOlustu -= KritikStokOlustu;
        base.Dispose(disposing);
    }
}
