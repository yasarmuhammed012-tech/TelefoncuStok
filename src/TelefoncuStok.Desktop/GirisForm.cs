using TelefoncuStok.Business;

namespace TelefoncuStok.Desktop;

// [KH-01d] Giris ekrani.
public sealed class GirisForm : Form
{
    public GirisForm(KimlikServisi kimlik, OturumYoneticisi oturum)
    {
        Text = "Telefoncu Stok - Giriş";
        Font = Tema.Govde;
        BackColor = Color.White;
        ClientSize = new Size(800, 560);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;

        var form = Tema.Yigin();
        form.Controls.Add(Tema.Etiket("Hoş geldiniz", Tema.Baslik, Tema.Metin));
        form.Controls.Add(Tema.Etiket("Devam etmek için hesabınıza giriş yapın.", Tema.Govde, Tema.SolukMetin));
        var eposta = Tema.Alan(form, "E-posta", new TextBox { PlaceholderText = "ornek@ornek.test" });
        var parola = Tema.Alan(form, "Parola", new TextBox { UseSystemPasswordChar = true });

        var goster = new CheckBox { Text = "Parolayı göster", AutoSize = true, Font = Tema.Kucuk, ForeColor = Tema.SolukMetin, Margin = new Padding(0, 2, 0, 12) };
        goster.CheckedChanged += (_, _) => parola.UseSystemPasswordChar = !goster.Checked;
        form.Controls.Add(goster);

        var giris = Tema.BirincilDugme("Giriş yap");
        giris.Dock = DockStyle.Fill;
        giris.Margin = new Padding(0, 0, 0, 14);
        form.Controls.Add(giris);

        // Demo hesaplar: tek tikla e-posta ve parola doldurulur.
        var demo = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Margin = new Padding(0) };
        demo.Controls.Add(Tema.Etiket($"Demo hesaplar (parola {Demo.Parola}):", Tema.Kucuk, Tema.SolukMetin));
        foreach (var (dukkan, hesaplar) in new[]
        {
            ("Telefoncu Merkez", new[] { ("Yönetici", Demo.Yonetici), ("Satıcı", Demo.Satici) }),
            ("Deniz GSM", new[] { ("Yönetici", Demo.DenizYonetici), ("Satıcı", Demo.DenizSatici) }),
        })
        {
            var satir = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 4, 0, 0) };
            satir.Controls.Add(Tema.Etiket(dukkan + ":", Tema.Kucuk, Tema.Metin));
            foreach (var (ad, adres) in hesaplar)
            {
                var baglanti = new LinkLabel { Text = ad, AutoSize = true, LinkColor = Tema.Birincil, Font = Tema.Kucuk, Margin = new Padding(8, 0, 0, 0) };
                baglanti.LinkClicked += (_, _) =>
                {
                    eposta.Text = adres;
                    parola.Text = Demo.Parola;
                };
                satir.Controls.Add(baglanti);
            }
            demo.Controls.Add(satir);
        }
        form.Controls.Add(demo);

        var sag = new Panel { Dock = DockStyle.Fill, Padding = new Padding(52, 56, 52, 24) };
        sag.Controls.Add(form);
        Controls.Add(sag);
        Controls.Add(TanitimPaneli());
        AcceptButton = giris;

        giris.Click += (_, _) =>
        {
            if (!Arayuz.Dene(() => kimlik.GirisYap(eposta.Text, parola.Text)))
            {
                parola.Clear();
                return;
            }
            // Masaustu uygulamasi dukkan calisanlari icindir; musteriler web magazasini kullanir.
            if (oturum.Rol == Domain.Rol.Musteri)
            {
                kimlik.CikisYap();
                MessageBox.Show(this, "Bu uygulama dükkan çalışanları içindir. Müşteri hesabıyla web mağazasından sipariş verebilirsiniz.",
                    "Müşteri hesabı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
                DialogResult = DialogResult.OK;
            parola.Clear();
        };
    }

    private static Panel TanitimPaneli()
    {
        const int genislik = 260;
        var icerik = Tema.Yigin();
        icerik.Controls.Add(Tema.Etiket("Telefoncu Stok", Tema.Baslik, Color.White, genislik));
        var aciklama = Tema.Etiket("Telefon ve aksesuar dükkanı için stok ve satış takibi.", Tema.Govde, Tema.BirincilSoluk, genislik);
        aciklama.Margin = new Padding(0, 0, 0, 28);
        icerik.Controls.Add(aciklama);
        foreach (var madde in new[] { "Ürünleri ve stokları yönetin", "Satış yapın, stok kendiliğinden düşsün", "Kritik stok uyarısı ve raporlar" })
            icerik.Controls.Add(Tema.Etiket("✓  " + madde, Tema.Govde, Color.White, genislik));
        var surum = Tema.Etiket(UygulamaSurumu.Metin, Tema.Kucuk, Tema.BirincilSoluk, genislik);
        surum.Margin = new Padding(0, 28, 0, 0);
        icerik.Controls.Add(surum);

        var panel = new Panel { Dock = DockStyle.Left, Width = 320, BackColor = Tema.Koyu, Padding = new Padding(30, 56, 30, 24) };
        panel.Controls.Add(icerik);
        return panel;
    }
}
