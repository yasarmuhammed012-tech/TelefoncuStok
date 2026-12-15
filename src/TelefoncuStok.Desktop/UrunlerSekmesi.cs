using TelefoncuStok.Business;
using TelefoncuStok.Domain;

namespace TelefoncuStok.Desktop;

// [KH-02a] Urun listesi, arama, kategori filtresi ve yonetici islemleri.
public sealed class UrunlerSekmesi : UserControl
{
    private const string TumKategoriler = "Tüm kategoriler";

    private readonly Servisler _s;
    private readonly DataGridView _tablo = Tema.Tablo();
    private readonly TextBox _arama = new() { PlaceholderText = "Ad, marka veya uyumlu model", Width = 280 };
    private readonly ComboBox _kategori = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 170 };
    private readonly Label _durum = Tema.Etiket("", Tema.KucukKalin, Tema.SolukMetin);

    public UrunlerSekmesi(Servisler servisler)
    {
        _s = servisler;
        var yonetici = servisler.Oturum.Rol == Rol.Yonetici;

        Tema.Sutun(_tablo, "no", "No", 32, sayi: true);
        Tema.Sutun(_tablo, "kategori", "Kategori", 70);
        Tema.Sutun(_tablo, "urun", "Ürün", 280);
        Tema.Sutun(_tablo, "alis", "Alış", 75, sayi: true);
        Tema.Sutun(_tablo, "satis", "Satış", 75, sayi: true);
        Tema.Sutun(_tablo, "stok", "Stok", 45, sayi: true);
        Tema.Sutun(_tablo, "kritik", "Kritik sev.", 55, sayi: true);
        _tablo.Columns["alis"]!.Visible = yonetici; // satici alis fiyatini gormez

        _kategori.Items.Add(TumKategoriler);
        foreach (var k in Kategoriler.Tumu)
            _kategori.Items.Add(k);
        _kategori.SelectedIndex = 0;

        // [KH-03] Her harf yazildiginda ve kategori degistiginde liste yenilenir.
        _arama.TextChanged += (_, _) => Yenile();
        _kategori.SelectedIndexChanged += (_, _) => Yenile();

        var filtre = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, WrapContents = false };
        filtre.Controls.Add(_arama);
        filtre.Controls.Add(_kategori);
        if (yonetici)
        {
            var yeni = Tema.BirincilDugme("+ Yeni ürün");
            var duzenle = Tema.IkincilDugme("Düzenle");
            var stokGirisi = Tema.IkincilDugme("Stok girişi");
            var sil = Tema.IkincilDugme("Sil");
            yeni.Click += (_, _) => YeniUrun();             // [KH-04]
            duzenle.Click += (_, _) => Duzenle();           // [KH-05]
            stokGirisi.Click += (_, _) => StokGirisi();     // [KH-10]
            sil.Click += (_, _) => Sil();                   // [KH-06]
            _tablo.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) Duzenle(); };
            foreach (var d in new[] { yeni, duzenle, stokGirisi, sil })
            {
                d.Margin = new Padding(8, 0, 0, 0);
                filtre.Controls.Add(d);
            }
        }

        _durum.Dock = DockStyle.Bottom;
        _durum.Padding = new Padding(4, 8, 0, 0);
        _durum.Height = 30;
        _durum.AutoSize = false;

        var kart = new KartPanel { Dock = DockStyle.Fill, Padding = new Padding(1) };
        kart.Controls.Add(_tablo);

        Controls.Add(kart);
        Controls.Add(_durum);
        Controls.Add(filtre);
        Controls.Add(Tema.SayfaBasligi("Ürünler",
            yonetici ? "Stoktaki telefon ve aksesuarlar. Çift tıklayarak düzenleyebilirsiniz." : "Stoktaki telefon ve aksesuarlar."));
        kart.BringToFront();
    }

    // [KH-02a] Tabloyu doldurur; kritik stoktaki satirlar kirmizi gorunur.
    public void Yenile()
    {
        var kategori = _kategori.SelectedIndex > 0 ? (string)_kategori.SelectedItem! : null;
        Arayuz.Dene(() =>
        {
            var urunler = _s.Urunler.Listele(_arama.Text, kategori); // [KH-03a]
            _tablo.Rows.Clear();
            foreach (var u in urunler)
            {
                var i = _tablo.Rows.Add(u.Id, u.Kategori, u.DetayBilgisi(), Arayuz.Para(u.AlisFiyati),
                    Arayuz.Para(u.SatisFiyati), u.StokAdedi, u.KritikStok);
                var satir = _tablo.Rows[i];
                satir.Tag = u;
                if (u.KritikMi) // [KH-08f]
                {
                    satir.DefaultCellStyle.BackColor = Tema.KritikZemin;
                    satir.DefaultCellStyle.ForeColor = Tema.Hata;
                }
            }

            var kritik = _s.Urunler.KritikStoktakiler();
            _durum.Text = kritik.Count == 0
                ? $"{urunler.Count} ürün listelendi. Kritik stokta ürün yok."
                : $"{urunler.Count} ürün listelendi. Kritik stokta {kritik.Count} ürün var: "
                  + string.Join(", ", kritik.Take(4).Select(k => $"{k.Ad} ({k.StokAdedi})")) + (kritik.Count > 4 ? " …" : "");
            _durum.ForeColor = kritik.Count == 0 ? Tema.Basari : Tema.Hata;
        });
    }

    private Urun? Secili()
    {
        if (_tablo.CurrentRow?.Tag is Urun u)
            return u;
        MessageBox.Show(this, "Lütfen tablodan bir ürün seçin.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
        return null;
    }

    // [KH-04] Yeni urun penceresi.
    private void YeniUrun()
    {
        using var form = new UrunForm(_s.Urunler, null);
        if (form.ShowDialog(this) == DialogResult.OK)
            Yenile();
    }

    // [KH-05] Duzenleme penceresi.
    private void Duzenle()
    {
        if (Secili() is not { } u)
            return;
        using var form = new UrunForm(_s.Urunler, u);
        form.ShowDialog(this);
        Yenile();
    }

    // [KH-10] Mal kabulu (stok girisi).
    private void StokGirisi()
    {
        if (Secili() is not { } u)
            return;
        var adet = Arayuz.SayiSor(this, "Stok girişi", $"{u.DetayBilgisi()} — gelen adet", 1, 10_000);
        if (adet is null)
            return;
        if (Arayuz.Dene(() => _s.Urunler.StokGirisi(u.Id, adet.Value)))
            Yenile();
    }

    // [KH-06] Silme (onay sorulur).
    private void Sil()
    {
        if (Secili() is not { } u)
            return;
        var cevap = MessageBox.Show(this, $"'{u.DetayBilgisi()}' silinsin mi?\nGeçmiş satış kayıtları raporlarda kalır.",
            "Silme onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
        if (cevap == DialogResult.Yes && Arayuz.Dene(() => _s.Urunler.Sil(u.Id)))
            Yenile();
    }
}
